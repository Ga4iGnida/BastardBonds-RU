$PSNativeCommandUseErrorActionPreference=$false
$ErrorActionPreference='Stop'
# Compile the same string lookup code without any Unity binaries.
$source=Get-Content src/Russian.cs -Raw -Encoding utf8
$start=$source.IndexOf('    sealed class Entry')
$end=$source.IndexOf('    public static string Get(')
if($start -lt 0 -or $end -le $start){throw 'Cannot locate translation methods'}
$lookup=$source.Substring($start,$end-$start).Replace('Application.dataPath+"/Managed/BBRussian.tsv"','"ru.tsv"')
$code=@"
using System;
using System.IO;
using System.Collections.Generic;
class Test {
    static bool enabled=true;
$lookup
    static void Check(string input,string expected) {
        string got=Translate(input);
        if(got!=expected)throw new Exception(input+" => "+got);
    }
    static void Main(){
        Check("Torch","Факел");
        Check("  TORCH  ","  Факел  ");
        Check("Leftie","Левша");
        Check("Ёжик","Ёжик");
        Check("xTorchx","xTorchx");
        enabled=false;
        Check("Torch","Torch");
        Console.WriteLine("Lookup OK");
    }
}
"@
$code|Set-Content "$env:RUNNER_TEMP\Lookup.cs" -Encoding utf8
& "$env:windir\Microsoft.NET\Framework\v4.0.30319\csc.exe" /nologo /codepage:65001 "/out:$env:RUNNER_TEMP\Lookup.exe" "$env:RUNNER_TEMP\Lookup.cs"
if($LASTEXITCODE){throw 'Lookup build'}
& "$env:RUNNER_TEMP\Lookup.exe"
if($LASTEXITCODE){throw 'Lookup test'}
& .\Setup.exe . verify
if($LASTEXITCODE){throw 'Verification'}
$png=Get-Item help/Help_Overworld.png
try{
    Rename-Item -LiteralPath $png.FullName -NewName 'held.png'
    & .\Setup.exe . verify
    if($LASTEXITCODE -eq 0){throw 'Missing image was accepted'}
}finally{Rename-Item -LiteralPath help/held.png -NewName Help_Overworld.png}
& .\Setup.exe . verify
if($LASTEXITCODE){throw 'Verification after restore'}
