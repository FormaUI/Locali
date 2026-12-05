# Roadmap

The work Locali still has to do, in order, a line for each.

- **Decisions record:** `docs/decisions.md`, each decision Locali follows with what was decided, why and what was
  turned down, taken from the sessions' notes that hold them today and reviewed by the maintainer.
- **Requests register:** `docs/requests.md`, each request Locali answers under a number of its own with what it
  needs and the release that answers it, never naming a private consumer, and each release's changelog entry listing
  the requests it answers.
- **Features status:** `docs/features-status.md`, each feature with its state, the work that remains and the
  decisions open, each with a proposal.
- **Forma's runtime at a pinned commit:** CI builds against the tip of Forma's `dev`, so a change there can fail
  Locali's checks with no change of Locali's; it needs the maintainer's decision on pinning that commit in a file a
  Locali commit moves, with a scheduled run against the tip.
- **Nightly full gate:** the full gate on `dev` each night `dev` moved, filing each failure as an issue; it needs
  Dev Workflows' `actions/reach` to count from a commit the run names, since a scheduled run starts on `main`.
- **Linux tier on the machine:** the fast gate in a Linux container of the SDK Forma pins, with Forma's checkout
  beside it, run through `build.ps1`.
- **Runs' budgets:** the disk, the memory and the connections the fast and the full gate take, measured and stated
  in the README, with a run checked against them.
