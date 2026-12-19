# PRLab development instructions

## Coding and testing standards

Follow the `prlab-coding-guidelines` skill for all PRLab development, including its automated testing requirements and definition of done. Apply these requirements across every PRLab solution.

## Release processes after testing

- Always stop application servers, test runners, and other background processes started for development or testing as soon as testing is complete.
- Track the processes you start, including child processes, and shut them down before handing work back to the user.
- Verify that these processes have exited and released locks on build outputs, including DLLs and executables in `bin` and `obj` directories.
- Apply this cleanup even when testing fails or is interrupted.
- Preserve unrelated processes and services that the user started unless the user explicitly requests their shutdown.
