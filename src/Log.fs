module Log

open System
open Scriptorium

let private colorsEnabled =
    not Console.IsErrorRedirected
    && isNull (Environment.GetEnvironmentVariable "NO_COLOR")
    && Environment.GetEnvironmentVariable "TERM" <> "dumb"

let paint (style: string -> string) (text: string) =
    if colorsEnabled then
        style text
    else
        text

let log (message: string) = Console.Error.WriteLine message

let info message = log (paint Ink.cyan message)

let success message = log (paint Ink.green message)

let newLine () = Console.Error.WriteLine()

let error message = log (paint Ink.red message)

let warning message = log (paint Ink.yellow message)

let rec private messages (error: exn) =
    match error with
    | :? AggregateException as aggregate when aggregate.InnerExceptions.Count = 1 ->
        messages aggregate.InnerException
    | _ when isNull error.InnerException -> [ error.Message ]
    | _ -> error.Message :: messages error.InnerException

let exn (verbose: bool) (error: exn) =
    if verbose then
        log (string error)
    else
        messages error |> String.concat "\n" |> log
        newLine ()
        log (paint Ink.dim "Run the command again with --verbose to see the stack trace.")
