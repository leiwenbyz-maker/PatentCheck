param([switch]$Test)
$ErrorActionPreference="Stop"
Set-Location -LiteralPath $PSScriptRoot
$f="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$refs=@("System.Xaml.dll","System.IO.Compression.dll","System.Web.Extensions.dll","$f\WPF\PresentationFramework.dll","$f\WPF\PresentationCore.dll","$f\WPF\WindowsBase.dll")
$opts=@("/nologo","/optimize+","/codepage:65001","/resource:Main.xaml,Main.xaml","/resource:Collocations.txt,Collocations.txt","/resource:Words.xaml,Words.xaml","/win32icon:PatentCheck.ico",("/r:"+($refs -join ",")))
if($Test){$opts+=@("/target:exe","/out:Test.exe","/define:TEST","Tests.cs","Tests14.cs")}else{$opts+=@("/target:winexe","/out:PatentCheck.exe")}
& "$f\csc.exe" $opts App.cs Input.cs Headers.cs Rules.cs Words.cs Antecedents.cs ClaimTerms.cs Formal.cs Structure.cs Audit.cs Options.cs
if($LASTEXITCODE -ne 0){throw "Build failed"}
if($Test){& .\Test.exe --test "$PSScriptRoot";if($LASTEXITCODE -ne 0){throw "Tests failed"}}
