# Roadmap

The work Locali still has to do, in order, a line for each.

- **Forma's runtime at a pinned commit:** CI builds against the tip of Forma's `dev`, so a change there can fail
  Locali's checks with no change of Locali's; it waits on the maintainer's decision,
  [D11](decisions.md#d11-formas-runtime-at-a-pinned-commit).
- **Linux tier on the machine:** the fast gate in a Linux container of the SDK Forma pins, with Forma's checkout
  beside it, run through `build.ps1`.
- **Runs' budgets:** the disk, the memory and the connections the fast and the full gate take, measured and stated
  in the README, with a run checked against them.
