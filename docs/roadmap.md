# Roadmap

The work Locali still has to do, in order, a line for each. The next release waits for all of it, so a host upgrades
once for the whole of it.

1. **The reader holds to the runtime:** each file Locali's JSON reader passes and the runtime refuses is reported.
2. **One reader of the format:** Locali reads files through Forma's inspector,
   [L1](requests.md#l1-an-inspection-of-a-locale-file-through-the-runtimes-own-parser), and its engine references no
   format.
3. **Matching versions:** a release is built against a Forma release, and a run reports a project on another.
4. **The project's backend:** a run loads the format each project's backend declares.
