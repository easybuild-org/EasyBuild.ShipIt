module EasyBuild.ShipIt.Commands.Github

open EasyBuild.ShipIt.Types
open EasyBuild.ShipIt.Types.Settings
open EasyBuild.ShipIt.Orchestrators.Github

let run (settings: GithubSettings) =
    let orchestratorResolver =
        { new Orchestrator.IResolver with
            member __.GetOrchestrator(_remoteConfig: RemoteConfig) =
                GitHubOrchestrator() :> Orchestrator.IOrchestrator |> Ok
        }

    Default.execute settings.Shared orchestratorResolver
