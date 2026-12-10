param(
    [string]$Sdk = $env:ANDROID_SDK_ROOT,
    [string]$Jdk = $env:JAVA_HOME,
    [switch]$SideBySide
)
$ErrorActionPreference = "Stop"
if (!$Sdk -or !$Jdk) { throw 'Provide -Sdk and -Jdk, or configure ANDROID_SDK_ROOT and JAVA_HOME.' }
$root = (Resolve-Path "$PSScriptRoot/../..").Path
$work = "$root/Library/AndroidLanSupport"
$output = "$root/Builds/Android"
$platform = "$Sdk/platforms/android-35/android.jar"
$bt = (Get-ChildItem "$Sdk/build-tools" -Directory | Where-Object { $_.Name -match '^\d+\.\d+\.\d+$' } | Sort-Object { [version]$_.Name } -Descending | Select-Object -First 1).FullName
if (!(Test-Path $platform) -or !$bt) { throw 'Install Android SDK Platform 35 and Build Tools.' }
New-Item -ItemType Directory -Force $work,"$work/classes","$work/dex",$output | Out-Null
function Run($program, [string[]]$arguments) {
    & $program @arguments
    if ($LASTEXITCODE -ne 0) { throw "$program exited with $LASTEXITCODE" }
}
Run "$Jdk/bin/javac.exe" @('-encoding','UTF-8','--release','8','-classpath',$platform,'-d',"$work/classes","$PSScriptRoot/B17Wire.java","$PSScriptRoot/SupportActivity.java")
Run "$Jdk/bin/jar.exe" @('cf',"$work/code.jar",'-C',"$work/classes",'.')
$env:JAVA_HOME=$Jdk
Run "$bt/d8.bat" @('--lib',$platform,'--min-api','24','--output',"$work/dex","$work/code.jar")
$link = @('link','-I',$platform,'--manifest',"$PSScriptRoot/AndroidManifest.xml",'-o',"$work/unsigned.apk")
if ($SideBySide) {
    $link += @('--rename-manifest-package','com.bloodwoodsurvival.support.coop')
}
Run "$bt/aapt2.exe" $link
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip=[IO.Compression.ZipFile]::Open("$work/unsigned.apk",'Update')
try { [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,"$work/dex/classes.dex",'classes.dex') | Out-Null }
finally { $zip.Dispose() }
Run "$bt/zipalign.exe" @('-f','4',"$work/unsigned.apk","$work/aligned.apk")
$key = "$work/demo.keystore"
if (!(Test-Path $key)) {
    Run "$Jdk/bin/keytool.exe" @('-genkeypair','-keystore',$key,'-storepass','android','-keypass','android','-alias','demo','-keyalg','RSA','-validity','3650','-dname','CN=Bloodwood Local Demo')
}
$env:JAVA_HOME=$Jdk
$apk = if ($SideBySide) { "$output/Bloodwood-LAN-Coop.apk" } else { "$output/Bloodwood-LAN-Support.apk" }
Run "$bt/apksigner.bat" @('sign','--ks',$key,'--ks-pass','pass:android','--out',$apk,"$work/aligned.apk")
Run "$bt/apksigner.bat" @('verify','--verbose',$apk)
Write-Host $apk
