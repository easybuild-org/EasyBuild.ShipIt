module EasyBuild.ShipIt.Main

open System
open EasyBuild.Cli
open EasyBuild.ShipIt.Commands
open EasyBuild.ShipIt.Types
open EasyBuild.ShipIt.Types.Settings

[<RequireQualifiedAccess>]
module InitCommand =

    type Commands =
        | Changelog of InitChangelogSettings
        | Workflows of InitWorkflowsSettings
        | GitHub of InitGithubSettings

type Commands =
    | Default of SharedSettings
    | Version
    | Conventions
    | Github of GithubSettings
    | Init of InitCommand.Commands

let private sharedSettings =
    args {
        let! allowBranch =
            CliOption.create "--allow-branch" (Value.string |> Value.withPlaceholder "<VALUES>")
            |> CliOption.withHelp
                "List of branches that are allowed to be used to generate the changelog. Default is 'main'"
            |> CliOption.many

        and! mode =
            Value.choice
                [
                    "local", ReleaseMode.Local
                    "pull-request", ReleaseMode.PullRequest
                    "push", ReleaseMode.Push
                ]
            |> Value.withPlaceholder "<MODE>"
            |> CliOption.create "--mode"
            |> CliOption.withHelp
                "Mode of operation. Possible values are 'local', 'pull-request' and 'push'"
            |> CliOption.defaultTo ReleaseMode.PullRequest

        and! preRelease =
            CliOption.create "--pre-release" (Value.string |> Value.withPlaceholder "<PREFIX>")
            |> CliOption.withImplicitValue "beta"
            |> CliOption.withHelp
                "Indicate that the generated version is a pre-release version. Optionally, you can provide a prefix for the beta version. Default is 'beta'"
            |> CliOption.optional

        and! remoteHostname =
            CliOption.create
                "--remote-hostname"
                (Value.string |> Value.withPlaceholder "<HOSTNAME>")
            |> CliOption.withHelp "Git remote hostname, e.g. github.com, gitlab.com"
            |> CliOption.optional

        and! remoteOwner =
            CliOption.create "--remote-owner" (Value.string |> Value.withPlaceholder "<OWNER>")
            |> CliOption.withHelp "Git remote owner or organization name"
            |> CliOption.optional

        and! remoteRepo =
            CliOption.create "--remote-repo" (Value.string |> Value.withPlaceholder "<REPO>")
            |> CliOption.withHelp "Git remote repository name"
            |> CliOption.optional

        and! skipInvalidCommit =
            Flag.create "--skip-invalid-commit"
            |> Flag.withHelp "Skip invalid commits instead of failing"
            |> Flag.bool

        and! skipMergeCommit =
            Flag.create "--skip-merge-commit"
            |> Flag.withHelp
                "Skip merge commits when generating the changelog (commit messages starting with 'Merge ')"
            |> Flag.bool

        and! dryRun =
            Flag.create "--dry-run"
            |> Flag.withHelp "Preview the changes that would be made without actually applying them"
            |> Flag.bool

        return
            {
                AllowBranch =
                    if List.isEmpty allowBranch then
                        [ "main" ]
                    else
                        allowBranch
                Mode = mode
                PreRelease = preRelease
                RemoteHostname = remoteHostname
                RemoteOwner = remoteOwner
                RemoteRepo = remoteRepo
                SkipInvalidCommit = skipInvalidCommit
                SkipMergeCommit = skipMergeCommit
                DryRun = dryRun
                Cwd = Environment.CurrentDirectory
                GitRepositoryRoot = Git.getTopLevelDirectory ()
            }
    }

let private defaultCommand =
    args {
        let! settings = sharedSettings

        and! showVersion =
            Flag.create "--version"
            |> Flag.withShort 'v'
            |> Flag.withHelp "Show version information"

        return
            if showVersion then
                Version
            else
                Default settings
    }
    |> Command.create "release"
    |> Command.withHelp "Release the projects, detecting the Git provider from the git remote URL"
    |> Command.asDefault
    |> Command.hidden

let private githubCommand =
    args {
        let! shared = sharedSettings

        and! token =
            CliOption.create "--token" (Value.string |> Value.withPlaceholder "<TOKEN>")
            |> CliOption.withHelp
                "GitHub token to use for authentication. If not provided, it will use the GITHUB_TOKEN environment variable or the gh CLI authentication"

        return
            Github
                {
                    Shared = shared
                    Token = token
                }
    }
    |> Command.create "github"
    |> Command.withHelp "Publish to GitHub"

let private initCommand =
    Command.group
        "init"
        [
            args {
                let! path =
                    Argument.create "<PATH>" Value.file
                    |> Argument.withHelp
                        "Path where the changelog should be created. Defaults to CHANGELOG.md"
                    |> Argument.optional

                return
                    InitCommand.Changelog
                        {
                            Path = path
                            Cwd = Environment.CurrentDirectory
                        }
            }
            |> Command.create "changelog"
            |> Command.withHelp "Create a minimal changelog file"

            Args.succeed (
                InitCommand.Workflows
                    {
                        Cwd = Environment.CurrentDirectory
                    }
            )
            |> Command.create "workflows"
            |> Command.withHelp "Create recommended GitHub Actions workflows"

            args {
                let! org =
                    Flag.create "--org"
                    |> Flag.withHelp
                        "Also allow GitHub Actions to create and approve pull requests at the organization level. Requires the 'admin:org' scope"

                and! dryRun =
                    Flag.create "--dry-run"
                    |> Flag.withHelp "Preview the changes without applying them"

                return
                    InitCommand.GitHub
                        {
                            Org = org
                            DryRun = dryRun
                        }
            }
            |> Command.create "github"
            |> Command.withHelp "Apply recommended GitHub repository settings"
        ]
    |> Command.withHelp "Initialize project configuration and GitHub settings"
    |> Command.map Init

let private cli =
    Cli.create "shipit"
    |> Cli.withHelp
        "Automate changelog generation based on conventional commit messages and create pull requests for releases.

The tool will do its best to automatically detect the Git provider based on the git remote URL.
You can force it to use a specific provider using sub-commands, e.g. 'shipit github' to force using GitHub.

Learn more at https://github.com/easybuild-org/EasyBuild.ShipIt"
    |> Cli.withCommands
        [
            defaultCommand
            Args.succeed Version
            |> Command.create "version"
            |> Command.withHelp "Show version information"

            Args.succeed Conventions
            |> Command.create "conventions"
            |> Command.withHelp "List supported Conventional Commit types"
            githubCommand
            initCommand
        ]
    |> Cli.withGlobals (
        Flag.create "--verbose"
        |> Flag.withHelp "Show the stack trace when an error occurs"
        |> Flag.bool
    )

let private execute (verbose: bool) (command: Commands) =
    try
        match command with
        | Default settings -> Default.run settings
        | Version ->
            Log.info $"Version: %s{Version.value}"
            0
        | Conventions -> Conventions.run ()
        | Github settings -> Github.run settings
        | Init(InitCommand.Changelog settings) -> InitChangelog.run settings
        | Init(InitCommand.Workflows settings) -> InitWorkflows.run settings
        | Init(InitCommand.GitHub settings) -> InitGithub.run settings
    with error ->
        Log.error "An error occured, please review the logs above and details below."
        Log.exn verbose error
        1

[<EntryPoint>]
let main argv = cli |> Cli.run argv execute
