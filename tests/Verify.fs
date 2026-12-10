module EasyBuild.ShipIt.Tests.Verify

open Thoth.Yaml
open TUnit.Core
open Tests.Utils
open System.IO
open EasyBuild.ShipIt.Generate
open EasyBuild.ShipIt.Generate.Types
open EasyBuild.ShipIt.Types
open EasyBuild.ShipIt.Types.Settings

let private lastCommitReleased (isShallowRepository: unit -> bool) =
    let changelog (path: string) (lastCommitReleased: string option) =
        {
            File = FileInfo(path)
            Content = ""
            Versions = []
            Metadata =
                { ChangelogMetadata.Empty with
                    LastCommitReleased = lastCommitReleased
                }
        }

    Verify.lastCommitReleased
        "/repo"
        (fun sha -> sha = "known")
        isShallowRepository
        [
            changelog "/repo/CHANGELOG.md" (Some "known")
            changelog "/repo/a/CHANGELOG.md" (Some "unknown-a")
            changelog "/repo/b/CHANGELOG.md" None
            changelog "/repo/c/CHANGELOG.md" (Some "unknown-c")
        ]

type VerifyTests() =

    [<Test>]
    member _.``Verify.resolveRemoteConfig priorize CLI arguments``() =
        let actual =
            Verify.resolveRemoteConfig (
                { SharedSettings.create () with
                    RemoteHostname = Some "gitlab.com"
                    RemoteOwner = Some "owner"
                    RemoteRepo = Some "repo"
                }
            )

        let expected =
            Ok(
                {
                    Hostname = "gitlab.com"
                    Owner = "owner"
                    Repository = "repo"
                }
                : RemoteConfig
            )

        Expect.equal expected actual

    [<Test>]
    member _.``returns an error if not all `--remote-XXX` CLI arguments are provided``() =
        // Test some combinations of missing arguments
        [
            Verify.resolveRemoteConfig (
                { SharedSettings.create () with
                    RemoteHostname = Some "gitlab.com"
                    RemoteOwner = Some "owner"
                }
            )

            Verify.resolveRemoteConfig (
                { SharedSettings.create () with
                    RemoteHostname = Some "gitlab.com"
                    RemoteRepo = Some "repo"
                }
            )

            Verify.resolveRemoteConfig (
                { SharedSettings.create () with
                    RemoteOwner = Some "owner"
                }
            )
        ]
        |> List.iter (fun actual ->
            let expected =
                Error
                    """When using --remote-hostname, --remote-owner and --remote-repo they must be all provided."""

            Expect.equal expected actual
        )

    [<Test>]
    member _.``Verify.lastCommitReleased lists the changelogs whose commit does not exist``() =
        let actual = lastCommitReleased (fun () -> false)

        let expected: Result<unit, string> =
            Error
                """The last_commit_released of these changelogs is not a commit of this repository:
- a/CHANGELOG.md: unknown-a
- c/CHANGELOG.md: unknown-c

Fix or remove last_commit_released in their front matter."""

        Expect.equal expected actual

    [<Test>]
    member _.``Verify.lastCommitReleased mentions the fetch depth in a shallow clone``() =
        let actual = lastCommitReleased (fun () -> true)

        let expected: Result<unit, string> =
            Error
                """The last_commit_released of these changelogs is not a commit of this repository:
- a/CHANGELOG.md: unknown-a
- c/CHANGELOG.md: unknown-c

Fix or remove last_commit_released in their front matter.

This repository is a shallow clone, so the commit may exist but not be fetched. On CI, increase the fetch depth (for example 'fetch-depth: 0' with actions/checkout)."""

        Expect.equal expected actual
