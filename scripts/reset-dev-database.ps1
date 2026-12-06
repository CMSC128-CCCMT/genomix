$ErrorActionPreference = "Stop"

$repositoryRoot = Split-Path -Parent $PSScriptRoot
$apiProject = Join-Path $repositoryRoot "Genomix.Api\Genomix.Api.csproj"
$originalEnvironment = $env:ASPNETCORE_ENVIRONMENT

try {
    $env:ASPNETCORE_ENVIRONMENT = "Development"
    dotnet run --project $apiProject --no-launch-profile -- --reset-dev-database
    if ($LASTEXITCODE -ne 0) {
        throw "The development database reset failed (dotnet exit code $LASTEXITCODE)."
    }
}
finally {
    if ([string]::IsNullOrEmpty($originalEnvironment)) {
        Remove-Item Env:ASPNETCORE_ENVIRONMENT -ErrorAction SilentlyContinue
    }
    else {
        $env:ASPNETCORE_ENVIRONMENT = $originalEnvironment
    }
}
