$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Speech
$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$dialogue = Get-Content -LiteralPath (Join-Path $projectRoot 'Assets/Resources/Intro/MissionDialogue.json') -Raw | ConvertFrom-Json
if ($dialogue.voiceSource -like '*user supplied*') {
    throw 'MissionVoice now contains user recordings. Use import_recorded_voices.py; do not overwrite them with temporary Windows voices.'
}
$outputDir = Join-Path $projectRoot 'Assets/Resources/Intro/MissionVoice'
[IO.Directory]::CreateDirectory($outputDir) | Out-Null
foreach ($line in $dialogue.cues) {
    $synth = New-Object System.Speech.Synthesis.SpeechSynthesizer
    try {
        $synth.SelectVoice('Microsoft ' + $line.voice + ' Desktop')
        $synth.Rate = [int]$line.rate
        $format = New-Object System.Speech.AudioFormat.SpeechAudioFormatInfo(48000, [System.Speech.AudioFormat.AudioBitsPerSample]::Sixteen, [System.Speech.AudioFormat.AudioChannel]::Mono)
        $synth.SetOutputToWaveFile((Join-Path $outputDir ($line.id + '.wav')), $format)
        $synth.Speak([string]$line.text)
    } finally { $synth.Dispose() }
    Write-Output $line.id
}
