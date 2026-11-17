# Run with Windows PowerShell 5.1. Replace these English placeholder takes
# with matching recorded Emma lines at the same paths when available.
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Speech
$folder=Join-Path $PSScriptRoot '../../Assets/Resources/BiologicalLab/Radio'
$cues=Get-Content -Raw -Encoding UTF8 (Join-Path $folder 'Cues.json') | ConvertFrom-Json
$voice=New-Object System.Speech.Synthesis.SpeechSynthesizer
try {
    $voice.SelectVoice('Microsoft Zira Desktop')
    $voice.Rate=-1
    foreach($cue in $cues.lines) {
        $voice.SetOutputToWaveFile((Join-Path $folder ($cue.id+'.wav')))
        $voice.Speak($cue.en)
        $voice.SetOutputToNull()
    }
} finally { $voice.Dispose() }
