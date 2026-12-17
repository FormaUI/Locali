namespace Forma.Locali.Projects;

using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;

using Microsoft.CodeAnalysis;

/// <summary>The reference assemblies the SDK's F# compiler writes for the F# projects of a load, each compiled once and held in memory.</summary>
/// <remarks>
/// The compiler writes each assembly into a temporary folder of its own, which is removed as soon as the assembly is read, so no
/// path of it outlives the compile. As many compilers run at once as the machine has cores, and disposing waits for each compile
/// under way to end.
/// </remarks>
internal sealed class FSharpReferenceAssemblies : IAsyncDisposable
{
    // Each option naming a file the compiler would write beside the project's own output, or one it reads only to embed, and
    // each turning warnings into errors, none of which a reference assembly needs.
    private static readonly string[] DroppedOptions =
    [
        "-o:", "--out:", "--refout:", "--refonly", "--doc:", "--pdb:", "--sig:", "--sourcelink:", "--embed", "--debug", "--warnaserror",
        "--resource:", "--linkresource:", "--win32res:", "--win32manifest:",
    ];

    private readonly ConcurrentDictionary<string, Lazy<Task<MetadataReference?>>> _compiled = new(StringComparer.OrdinalIgnoreCase);
    private readonly SemaphoreSlim _compilers = new(Environment.ProcessorCount);

    /// <summary>The project's reference assembly, or null where the compiler failed, compiled on the first call for the project and shared by every later one.</summary>
    /// <param name="call">The compiler's call for the project.</param>
    /// <param name="cancellationToken">Stops the compiler.</param>
    public Task<MetadataReference?> CompileAsync(FSharpCompilerCall call, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(call);

        return _compiled.GetOrAdd(call.ProjectPath, _ => new(() => RunAsync(call, cancellationToken))).Value;
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        // A compile no caller awaits, where another failure ended the load, reports nothing of its own, since that failure is the one
        // the load reports.
        await Task.WhenAll(_compiled.Values.Where(compile => compile.IsValueCreated).Select(compile => (Task)compile.Value))
            .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        _compilers.Dispose();
    }

    private static bool IsKept(string argument)
        => argument is not ("-g" or "-g+" or "-g-") && !DroppedOptions.Any(option => argument.StartsWith(option, StringComparison.Ordinal));

    private static async Task<MetadataReference?> CompileIntoAsync(FSharpCompilerCall call, string folder, CancellationToken cancellationToken)
    {
        var assembly = Path.Combine(folder, call.OutputFileName);
        var responseFile = Path.Combine(folder, "fsc.rsp");

        // The compiler reads one argument a line, so a path holding a space needs no quotes.
        await File.WriteAllLinesAsync(responseFile, [.. call.Arguments.Where(IsKept), $"--out:{assembly}", "--refonly"], cancellationToken).ConfigureAwait(false);

        var start = new ProcessStartInfo(call.Host)
        {
            WorkingDirectory = Path.GetDirectoryName(call.ProjectPath)!,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        start.ArgumentList.Add(call.Compiler);
        start.ArgumentList.Add($"@{responseFile}");

        Process process;
        try
        {
            process = Process.Start(start) ?? throw new Win32Exception();
        }
        catch (Win32Exception exception)
        {
            throw new InvalidOperationException($"The F# compiler '{call.Compiler}' didn't start under '{call.Host}' for '{Path.GetFileName(call.ProjectPath)}': {exception.Message}", exception);
        }

        // What the compiler writes is read to its end, so a full stream never stalls it, and left unused, since the assembly it
        // writes, or doesn't, is the whole answer.
        using var started = process;
        var written = Task.WhenAll(process.StandardOutput.ReadToEndAsync(CancellationToken.None), process.StandardError.ReadToEndAsync(CancellationToken.None));

        try
        {
            await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync(CancellationToken.None).ConfigureAwait(false);

            throw;
        }

        await written.ConfigureAwait(false);

        return process.ExitCode == 0 && File.Exists(assembly)
            ? MetadataReference.CreateFromImage(await File.ReadAllBytesAsync(assembly, cancellationToken).ConfigureAwait(false))
            : null;
    }

    // A folder the compiler wrote into is removed as soon as its assembly is read. A file a scanner still holds is waited on for about
    // three seconds, and one held longer fails the load, naming the folder; where the compile is already throwing, its exception is
    // the one reported, so the folder is removed once, as far as it can be.
    private static async Task RemoveAsync(string folder, bool isCompileThrowing)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                Directory.Delete(folder, recursive: true);

                return;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                if (isCompileThrowing)
                {
                    return;
                }

                if (attempt == 6)
                {
                    throw new IOException($"The folder '{folder}' the F# compiler wrote a reference assembly into couldn't be removed: {exception.Message}", exception);
                }

                await Task.Delay(100 << (attempt - 1), CancellationToken.None).ConfigureAwait(false);
            }
        }
    }

    private async Task<MetadataReference?> RunAsync(FSharpCompilerCall call, CancellationToken cancellationToken)
    {
        await _compilers.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), $"locali-{Guid.NewGuid():N}")).FullName;
            var hasReturned = false;
            try
            {
                var compiled = await CompileIntoAsync(call, folder, cancellationToken).ConfigureAwait(false);
                hasReturned = true;

                return compiled;
            }
            finally
            {
                await RemoveAsync(folder, isCompileThrowing: !hasReturned).ConfigureAwait(false);
            }
        }
        finally
        {
            _compilers.Release();
        }
    }
}
