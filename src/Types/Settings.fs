module EasyBuild.ShipIt.Types.Settings

open EasyBuild.ShipIt.Types

type InitChangelogSettings =
    {
        Path: string option
        /// <summary>
        /// The working directory. Tests set it to a temporary directory.
        /// </summary>
        Cwd: string
    }

type InitWorkflowsSettings =
    {
        /// <summary>
        /// The working directory. Tests set it to a temporary directory.
        /// </summary>
        Cwd: string
    }

type InitGithubSettings =
    {
        Org: bool
        DryRun: bool
    }

type SharedSettings =
    {
        AllowBranch: string list
        Mode: ReleaseMode
        PreRelease: string option
        RemoteHostname: string option
        RemoteOwner: string option
        RemoteRepo: string option
        SkipInvalidCommit: bool
        SkipMergeCommit: bool
        DryRun: bool
        /// <summary>
        /// The directory where the changelog files are searched.
        /// </summary>
        Cwd: string
        /// <summary>
        /// Absolute path to the root of the git repository.
        /// </summary>
        GitRepositoryRoot: string
    }

module SharedSettings =

    let create () : SharedSettings =
        {
            AllowBranch = [ "main" ]
            Mode = ReleaseMode.PullRequest
            PreRelease = None
            RemoteHostname = None
            RemoteOwner = None
            RemoteRepo = None
            SkipInvalidCommit = false
            SkipMergeCommit = false
            DryRun = false
            Cwd = System.Environment.CurrentDirectory
            GitRepositoryRoot = Git.getTopLevelDirectory ()
        }

type GithubSettings =
    {
        Shared: SharedSettings
        Token: string option
    }
