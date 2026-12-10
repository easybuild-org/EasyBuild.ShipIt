module EasyBuild.ShipIt.Generate.DryRun

open Scriptorium
open EasyBuild.ShipIt.Types
open EasyBuild.ShipIt.Generate.Types

let private heading (title: string) =
    Log.log (Log.paint (Ink.underline >> Ink.bold) title)
    Log.newLine ()

let private writeRows (rows: (string * string) list) =
    let width = rows |> List.map (fst >> String.length) |> List.max

    for label, value in rows do
        Log.log $"  %s{Log.paint Ink.bold (label.PadRight width)}  %s{value}"

let private renderSummary (releaseContexts: ReleaseContext list) (gitRepositoryRoot: string) =
    let version (releaseContext: ReleaseContext) =
        match releaseContext with
        | NoVersionBumpRequired _ -> Log.paint Ink.dim "no release"
        | BumpRequired bumpInfo ->
            let newVersion = Log.paint Ink.green (bumpInfo.NewVersion.ToString())

            if bumpInfo.Changelog.Versions.IsEmpty then
                newVersion
            else
                let lastVersion = bumpInfo.Changelog.LastVersion.ToString()
                $"""%s{lastVersion} %s{Log.paint Ink.dim "->"} %s{newVersion}"""

    let dependencies (releaseContext: ReleaseContext) =
        match releaseContext.DependencyNames with
        | [] -> ""
        | names ->
            let text = names |> String.concat ", "
            "  " + Log.paint Ink.dim $"(updates %s{text})"

    let name (releaseContext: ReleaseContext) =
        match releaseContext with
        | NoVersionBumpRequired changelogInfo -> changelogInfo.NameOrDirectoryPath gitRepositoryRoot
        | BumpRequired bumpInfo -> bumpInfo.Changelog.NameOrDirectoryPath gitRepositoryRoot

    heading "Release preview"

    releaseContexts
    |> List.map (fun releaseContext ->
        name releaseContext, version releaseContext + dependencies releaseContext
    )
    |> writeRows

let private renderPullRequestSummary
    (remoteConfig: RemoteConfig)
    (releaseContexts: ReleaseContext list)
    (settings: Settings.SharedSettings)
    =

    let currentBranch = Git.getHeadBranchName ()

    let prContext =
        PullRequest.PullRequestContext(
            releaseContexts,
            settings.GitRepositoryRoot,
            remoteConfig,
            currentBranch
        )

    let valueOrError (result: Result<string, string>) =
        match result with
        | Ok value -> value
        | Error error -> Log.paint Ink.red error

    if prContext.ShouldCreate() then
        Log.newLine ()
        heading "Pull request"

        writeRows
            [
                "Branch", valueOrError prContext.BranchName
                "Title", valueOrError prContext.Title
            ]

let preview
    (remoteConfig: RemoteConfig)
    (releaseContexts: ReleaseContext list)
    (settings: Settings.SharedSettings)
    =
    let hasBumps =
        releaseContexts
        |> List.exists (
            function
            | BumpRequired _ -> true
            | _ -> false
        )

    Log.newLine ()

    if not hasBumps then
        Log.info "No changelog would be bumped, nothing to ship."
    else
        renderSummary releaseContexts settings.GitRepositoryRoot

        renderPullRequestSummary remoteConfig releaseContexts settings
