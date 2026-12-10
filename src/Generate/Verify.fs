module EasyBuild.ShipIt.Generate.Verify

open System.IO
open EasyBuild.ShipIt.Types
open EasyBuild.ShipIt.Generate.Types

let branch (settings: Settings.SharedSettings) =
    let currentBranchName = Git.getHeadBranchName ()

    if List.contains currentBranchName settings.AllowBranch then
        Ok()
    else
        let allowedBranch =
            settings.AllowBranch |> List.map (String.prepend "- ") |> String.concat "\n"

        Error
            $"""Branch '%s{currentBranchName}' is not allowed to generate the changelog.

Allowed branches are:
%s{allowedBranch}

You can use the --allow-branch option to allow other branches."""

let dirty () =
    if Git.isDirty () then
        Error
            "Repository is dirty. Please commit or stash your changes before generating the changelog."
    else
        Ok()

let resolveRemoteConfig (settings: Settings.SharedSettings) =
    match settings.RemoteHostname, settings.RemoteOwner, settings.RemoteRepo with
    | Some hostname, Some owner, Some repo ->
        {
            Hostname = hostname
            Owner = owner
            Repository = repo
        }
        |> Ok

    | None, None, None ->
        match Git.tryFindRemote () with
        | Ok remote ->
            {
                Hostname = remote.Hostname
                Owner = remote.Owner
                Repository = remote.Repository
            }
            |> Ok
        | Error error -> Error error

    | _ ->
        Error
            """When using --remote-hostname, --remote-owner and --remote-repo they must be all provided."""

let lastCommitReleased
    (gitRepositoryRoot: string)
    (commitExists: string -> bool)
    (isShallowRepository: unit -> bool)
    (changelogs: ChangelogInfo list)
    =
    let missing =
        changelogs
        |> List.choose (fun changelog ->
            match changelog.Metadata.LastCommitReleased with
            | Some sha when not (commitExists sha) ->
                let path =
                    Path
                        .GetRelativePath(gitRepositoryRoot, changelog.File.FullName)
                        .Replace(Path.DirectorySeparatorChar, '/')

                Some $"- %s{path}: %s{sha}"
            | _ -> None
        )

    if missing.IsEmpty then
        Ok()
    else
        let lines = missing |> String.concat "\n"

        let shallowHint =
            if isShallowRepository () then
                "\n\nThis repository is a shallow clone, so the commit may exist but not be fetched. On CI, increase the fetch depth (for example 'fetch-depth: 0' with actions/checkout)."
            else
                ""

        Error
            $"""The last_commit_released of these changelogs is not a commit of this repository:
%s{lines}

Fix or remove last_commit_released in their front matter.%s{shallowHint}"""
