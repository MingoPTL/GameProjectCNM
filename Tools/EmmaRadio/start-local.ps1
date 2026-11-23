$ErrorActionPreference = 'Stop'
$startedOllama = $null
try {
    $projectRoot = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
    $python = Join-Path $projectRoot '.local\emma-python\python.exe'
    if (!(Test-Path -LiteralPath $python)) {
        throw 'Emma Python environment is missing. See B17_LAB_GUIDE.md for local setup.'
    }
    $configPath = Join-Path $projectRoot '.local\emma-config.json'
    if (Test-Path -LiteralPath $configPath) {
        $config = Get-Content -LiteralPath $configPath -Raw | ConvertFrom-Json
        $ollama = $config.ollamaExe
        $env:OLLAMA_MODELS = $config.modelsDir
        if (!(Test-Path -LiteralPath $env:OLLAMA_MODELS)) { throw 'Configured model directory is unavailable.' }
    } else {
        $ollamaCommand = Get-Command ollama -ErrorAction SilentlyContinue
        $ollama = if ($ollamaCommand) { $ollamaCommand.Source } else {
            Join-Path $env:LOCALAPPDATA 'Programs\Ollama\ollama.exe'
        }
        $savedModels = [Environment]::GetEnvironmentVariable('OLLAMA_MODELS', 'User')
        if ($savedModels) { $env:OLLAMA_MODELS = $savedModels }
    }
    if (!(Test-Path -LiteralPath $ollama)) { throw 'Install Ollama for Windows first.' }
    $env:OLLAMA_URL = 'http://127.0.0.1:11434'
    $env:EMMA_MODEL = 'qwen2.5:7b'
    try {
        $null = Invoke-RestMethod "$env:OLLAMA_URL/api/tags" -TimeoutSec 3
    } catch {
        $startedOllama = Start-Process -FilePath $ollama -ArgumentList 'serve' -WindowStyle Hidden -PassThru
        $available = $false
        for ($attempt = 0; $attempt -lt 30; $attempt++) {
            Start-Sleep -Seconds 1
            try {
                $null = Invoke-RestMethod "$env:OLLAMA_URL/api/tags" -TimeoutSec 2
                $available = $true
                break
            } catch { }
        }
        if (!$available) { throw 'Ollama did not start. Open Ollama and try again.' }
    }
    $models = Invoke-RestMethod "$env:OLLAMA_URL/api/tags" -TimeoutSec 5
    if ($env:EMMA_MODEL -notin @($models.models.name)) {
        throw 'Model is missing. Run: ollama pull qwen2.5:7b'
    }
    try {
        $health = Invoke-RestMethod 'http://127.0.0.1:8017/chat/health' -TimeoutSec 3
        if ($health.ready -and $health.model -eq $env:EMMA_MODEL) {
            Write-Host 'Emma is already running. Open Unity and press T in game.'
            exit 0
        }
        throw 'Port 8017 is occupied by another or unready service. Close it before starting Emma.'
    } catch [System.Net.WebException] {
        if ($_.Exception.Status -ne [System.Net.WebExceptionStatus]::ConnectFailure) { throw }
    }
    Set-Location -LiteralPath $PSScriptRoot
    foreach ($asset in @('encoder.onnx', 'tokenizer.json', 'revision.txt')) {
        if (!(Test-Path -LiteralPath $asset)) { throw 'Radio assets are missing. Run python radio.py download in Tools/EmmaRadio.' }
    }
    Write-Host 'Starting Emma with Qwen 2.5 7B. Keep this window open while playing.'
    Write-Host 'Open Unity, start a new game, and press T. Press Ctrl+C here to stop Emma.'
    & $python -m uvicorn chat:app --host 127.0.0.1 --port 8017
    exit $LASTEXITCODE
} catch {
    Write-Host $_.Exception.Message -ForegroundColor Red
    exit 1
} finally {
    if ($startedOllama -and !$startedOllama.HasExited) {
        & $ollama stop qwen2.5:7b
        Stop-Process -Id $startedOllama.Id -ErrorAction SilentlyContinue
    }
}
