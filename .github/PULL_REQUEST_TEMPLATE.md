## What changes

<!-- One or two sentences: what this pull request changes and why. -->

## How it was checked

- [ ] `npx tsc -p tsconfig.app.json --noEmit` and `npm run build` in `ui/`
- [ ] `dotnet build` of the shell for my platform (`src/DevSweep.App` or `src/DevSweep.Mac`)
- [ ] `dotnet test tests/DevSweep.Tests`
- [ ] Tried the change in the app or in the UI preview (`npm run dev`)

## Screenshots

<!-- For UI changes, add a before and after screenshot. -->

## Safety

- [ ] Nothing is deleted, moved or sent without the user's confirmation
- [ ] New delete or move actions can be undone, or say clearly that they cannot
