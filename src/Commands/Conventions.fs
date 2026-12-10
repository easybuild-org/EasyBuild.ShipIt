module EasyBuild.ShipIt.Commands.Conventions

open Scriptorium
open EasyBuild.CommitParser.Types

let run () =
    let typeList =
        CommitParserConfig.Default.Types
        |> List.map (fun typeInfo ->
            let description =
                match typeInfo.Description with
                | Some text -> $": %s{text}"
                | None -> ""

            $"- %s{Log.paint Ink.bold typeInfo.Name}%s{description}"
        )
        |> String.concat "\n"

    Log.log
        $"""EasyBuild.Shipit follows the Conventional Commits specification.

    <type>[optional scope][optional !]: <description>

    [optional body]

    [optional footer]

The following commit types are supported:

%s{typeList}

Learn more:
    - https://www.conventionalcommits.org/en/v1.0.0/
    - https://github.com/easybuild-org/EasyBuild.ShipIt"""

    0
