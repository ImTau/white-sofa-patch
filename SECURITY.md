# Security and privacy

## Verify the download

Download `WhiteSofaPatch.exe` and `SHA256SUMS.txt` from the same GitHub release. Open PowerShell in the download folder and run [Get-FileHash](https://learn.microsoft.com/en-us/powershell/module/microsoft.powershell.utility/get-filehash) to calculate the executable's SHA-256 digest.

```powershell
Get-FileHash -Algorithm SHA256 -LiteralPath .\WhiteSofaPatch.exe
```

Compare all 64 hexadecimal characters with the `WhiteSofaPatch.exe` entry in the checksum file. Letter case does not matter. If the values differ, do not run the file. A match checks file integrity, but someone able to replace both files could supply a matching checksum.

## Verify the build

For an attested release, use an authenticated [GitHub CLI](https://cli.github.com/manual/gh_attestation_verify) to verify the executable against this repository. Replace `OWNER/REPOSITORY` with the owner and repository name from the trusted release page.

```powershell
gh attestation verify .\WhiteSofaPatch.exe --repo OWNER/REPOSITORY
```

Check that the reported workflow and source revision correspond to the release. A [GitHub attestation](https://docs.github.com/en/actions/concepts/security/artifact-attestations) ties the file to a build. It does not certify the program's safety or grant Windows publisher trust. Local builds can have different hashes and do not receive the workflow's attestation.

The executable has no Windows Authenticode signature. Keep antivirus and Windows security protections enabled.

## Local files and privacy

Run as a normal user with the game closed. Use only your own trusted Steam library on a local fixed drive. The tool reads Steam library locations, checks the installed build and writes the four configuration files, the opening map, a local backup and temporary files for replacement. It refuses linked game paths. The executable has no network client or privileged service.

Keep the backup private. It includes your original settings and a copy of the opening map. Its checksums detect accidental changes. They do not protect against someone who can replace both files and checksums. Close the game and keep the backup if a write fails. Restore is a full-file operation. It can replace changes you made after patching.

The game and Steam have their own network and diagnostic behavior. UDK launch logs can include a computer name, Windows account, local address, device information and installation paths. Keep those logs, saved games, Steam data, crash dumps, screenshots with overlays and local build directories out of public reports.

## Reporting an issue

Report security issues privately through GitHub's security reporting feature if enabled.
