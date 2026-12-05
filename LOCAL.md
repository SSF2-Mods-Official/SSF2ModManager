# On this PC only

These paths are gitignored. They are not part of the app source. Do not delete them to "clean the repo."

| Path | Why it is here |
| --- | --- |
| `.as3mxml-unpackaged-anes` | Junction the AIR debugger uses on F5 so the ANE path has no spaces. |
| `.tools-cache` | Download cache for `scripts\deps` and `scripts\release`. The scripts refill it. |
| `SSF2 Shell` | Junction to `SSF2 Shell Base\Build`. A dev launch under this repo finds the live game here when `LauncherInstallFolder` is empty. Setup on a user's PC writes `<exe>\SSF2 Shell` instead. |
| `work\youtube-archive` | Output and secrets for `tools\youtube-archive` (`youtube_client_secret.json`, `youtube_token.json`, scrape cache). |
