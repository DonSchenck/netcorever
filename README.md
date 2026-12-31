# netcorever
A utility that walks down a directory tree and reports the .NET Core project versions found.

## This is a Minimal Viable Product (MVP).
That is, it works with limitations and restrictions and is extremely opinionated and not-configurable.

## Want to help?
Pick an issue and contribute!

## Overview
netcorver runs in a directory and returns results for that directory and every child directory. Run it in your root directory and it'll take a long time but catch all your C#, F#, and VB.NET projects.

Here's an example:

<code>
➜  donschenck dotnet run -p /Users/dschenck/src/github/donschenck/netcorever
donschenck.csproj,netcoreapp3.1
netcorever.csproj,netcoreapp3.1
helloworld.csproj,netcoreapp2.1
mylocation.csproj,netcoreapp2.1
getOneCustomer.csproj,netcoreapp2.2
web.csproj,netcoreapp2.1
rest.csproj,netcoreapp2.1
foo.csproj,netcoreapp3.1
devfile-tutorial.csproj,netcoreapp3.0
webapi.csproj,netcoreapp3.0
locationms.csproj,netcoreapp2.0
MusicStore.Test.csproj,netcoreapp1.0;net451
E2ETests.csproj,netcoreapp1.0
MusicStore.csproj,netcoreapp1.0
MusicStore.Standalone.csproj,netcoreapp1.0
MusicStore.Test.csproj,netcoreapp1.0;net451
E2ETests.csproj,netcoreapp1.0
MusicStore.csproj,netcoreapp1.0
MusicStore.Standalone.csproj,netcoreapp1.0
HelloMvcApi.csproj,netcoreapp2.0
HelloWorld.csproj,netcoreapp2.0
HelloWeb.csproj,netcoreapp2.0
HelloWebStandalone.csproj,netcoreapp2.0
webapi.csproj,netcoreapp2.0
24 project(s) found.
22 .NET Core project(s) found
0 .NET Framework project(s) found
2 .NET Multi-framework project(s) found
</code>

## JSON output

Pass `--json` to write a single JSON document to standard output. For example, from the project directory run `dotnet run -- --json`.

```json
{
  "Projects": [{"Name": "app.csproj", "Version": "net8.0"}],
  "Summary": {"Total": 1, "Core": 1, "Framework": 0, "Multiple": 0, "NoFramework": 0}
}
```

The default text report is unchanged. In JSON mode a scan error goes to standard error and the command exits with status 1 without printing a partial report.

## What's missing/What's wrong?
* The starting path should be an optional command-line parameter
* Version totals could be a nice chart or table

... and probably much more.