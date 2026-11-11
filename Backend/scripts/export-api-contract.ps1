param(
    [string]$BaseUrl = "http://localhost:5206",
    [string]$OutDir = "..\docs"
)

New-Item -ItemType Directory -Force -Path $OutDir | Out-Null

$specFile = Join-Path $OutDir "swagger.json"
Invoke-WebRequest "$BaseUrl/swagger/v1/swagger.json" -OutFile $specFile -UseBasicParsing

$spec = Get-Content $specFile -Raw -Encoding UTF8 | ConvertFrom-Json

function Get-SchemaName($schema) {
    if (-not $schema) { return "" }
    if ($schema.'$ref') { return ($schema.'$ref' -split '/')[-1] }
    if ($schema.type -eq 'array') { return "List<" + (Get-SchemaName $schema.items) + ">" }
    return [string]$schema.type
}

$lines = @("# API routes", "", "| Method | Path | Request | Response |", "|---|---|---|---|")

foreach ($path in $spec.paths.PSObject.Properties) {
    foreach ($op in $path.Value.PSObject.Properties) {
        if ($op.Name -notin 'get', 'post', 'put', 'patch', 'delete') { continue }

        $request = ""
        if ($op.Value.requestBody) {
            $content = $op.Value.requestBody.content.PSObject.Properties | Select-Object -First 1
            $request = Get-SchemaName $content.Value.schema
            if (-not $request) { $request = $content.Name }
        }

        $response = ""
        $ok = $op.Value.responses.PSObject.Properties | Where-Object { $_.Name -like '2*' } | Select-Object -First 1
        if ($ok -and $ok.Value.content) {
            $content = $ok.Value.content.PSObject.Properties | Select-Object -First 1
            $response = Get-SchemaName $content.Value.schema
        }

        $lines += "| $($op.Name.ToUpper()) | $($path.Name) | $request | $response |"
    }
}

$lines | Set-Content (Join-Path $OutDir "routes.md") -Encoding UTF8
Write-Host "Done: $specFile and $(Join-Path $OutDir 'routes.md') ($($lines.Count - 4) routes)"
