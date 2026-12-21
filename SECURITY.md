# Security and privacy

Download the executable from the maintainer's release and compare its SHA-256 with the release checksum. The checksum detects a mismatch. It is not proof of the publisher's identity. This build has no signing certificate. Do not disable antivirus or change execution policy to run it.

Run as a normal user with the game closed. Use only your own trusted Steam library on a local fixed drive. The tool reads Steam library locations, checks the installed build and writes the four configuration files, the opening map, a local backup and temporary files for replacement. It refuses linked game paths. The executable has no network client or privileged service.

Keep the backup private. It includes your original settings and a copy of the opening map. Its checksums detect accidental changes. They do not protect against someone who can replace both files and checksums. Close the game and keep the backup if a write fails. Restore is a full-file operation. It can replace changes you made after patching.

The game and Steam have their own network and diagnostic behavior. UDK launch logs can include a computer name, Windows account, local address, device information and installation paths. Keep those logs, saved games, Steam data, crash dumps, screenshots with overlays and local build directories out of public reports.

Report security issues privately through GitHub's security reporting feature if enabled, or contact the maintainer privately. Include the patch version, game build, relevant action and a short description with personal information removed. Do not attach game files or unredacted logs.
