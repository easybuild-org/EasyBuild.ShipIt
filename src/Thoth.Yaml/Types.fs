namespace Thoth.Yaml

open System.IO
open YamlDotNet.Core
open YamlDotNet.RepresentationModel

type ErrorReason =
    | BadPrimitive of string * YamlNode
    | BadPrimitiveExtra of string * YamlNode * string
    | BadType of string * YamlNode
    | BadField of string * YamlNode
    | BadPath of string * YamlNode * string
    | TooSmallArray of string * YamlNode
    | FailMessage of string
    | BadOneOf of DecoderError list

and DecoderError = string * ErrorReason

type Decoder<'T> = YamlNode -> Result<'T, DecoderError>

type Encoder<'T> = 'T -> YamlNode

[<RequireQualifiedAccess>]
module internal YamlWriter =

    let write (settings: EmitterSettings) (node: YamlNode) =
        use writer = new StringWriter()
        YamlStream(YamlDocument(node)).Save(Emitter(writer, settings), false)
        let text = writer.ToString()
        // YamlStream.Save always ends the document with an explicit "..." marker.
        let documentEnd = "..." + writer.NewLine

        if text.EndsWith(documentEnd) then
            text.Substring(0, text.Length - documentEnd.Length)
        else
            text
