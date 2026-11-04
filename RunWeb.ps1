# Runs BeerTaste.Web in Debug configuration with dotnet watch, rebuilding and restarting on file changes.
# Uses the Development environment so session cookies work over plain http://localhost.
# Press Ctrl+C to stop.

$previousEnvironment = $env:ASPNETCORE_ENVIRONMENT
$env:ASPNETCORE_ENVIRONMENT = "Development"

try {
    dotnet watch run --project "$PSScriptRoot/BeerTaste.Web/BeerTaste.Web.fsproj" --configuration Debug
}
finally {
    $env:ASPNETCORE_ENVIRONMENT = $previousEnvironment
}

exit $LastExitCode
