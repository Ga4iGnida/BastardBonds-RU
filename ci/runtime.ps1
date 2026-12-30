$ErrorActionPreference='Stop'
$ref=Join-Path $env:RUNNER_TEMP 'BBRefs'
New-Item $ref -ItemType Directory -Force | Out-Null
$core="$env:windir\Microsoft.NET\Framework\v2.0.50727\mscorlib.dll"
if (!(Test-Path $core)) {
    nuget install Microsoft.NETFramework.ReferenceAssemblies.net35 -Version 1.0.3 -Source https://api.nuget.org/v3/index.json -OutputDirectory $ref -NonInteractive
    if ($LASTEXITCODE) {throw 'Cannot acquire .NET 3.5 reference assemblies'}
    $core=(Get-ChildItem $ref -Filter mscorlib.dll -Recurse | Select-Object -First 1).FullName
}
$csc="$env:windir\Microsoft.NET\Framework\v4.0.30319\csc.exe"
$options=@('/nologo','/codepage:65001','/noconfig','/nostdlib','/target:library',"/r:$core")
& $csc @options "/out:$ref\UnityEngine.dll" ci\UnityApi.cs
if ($LASTEXITCODE) {throw 'Cannot compile Unity API declarations'}
& $csc @options /out:BBRussian.dll "/r:$ref\UnityEngine.dll" src\Russian.cs src\Alphabet.cs src\Display.cs
if ($LASTEXITCODE) {throw 'Runtime build failed'}

Add-Type -Path "$pwd/Mono.Cecil.dll"
$module=[Mono.Cecil.ModuleDefinition]::ReadModule("$pwd/BBRussian.dll")
try {
    $refs=@($module.AssemblyReferences.FullName | Sort-Object)
    if ($module.RuntimeVersion -ne 'v2.0.50727' -or $refs.Count -ne 2 -or
        $refs[0] -ne 'mscorlib, Version=2.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089' -or
        $refs[1] -ne 'UnityEngine, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null') {throw "Unexpected dependencies: $refs"}
    foreach($type in 'Russian','DisplayRU','FrameRU','Alphabet'){
        if(!$module.GetType($type)){throw "Missing $type"}
    }
    # While the runtime sources match 1.0.1, compare all method instructions with the
    # published build compiled against the Steam assemblies. Ignore timestamp and MVID.
    $same=$true
    foreach($file in 'Russian.cs','Alphabet.cs','Display.cs'){
        if((Get-Content "src/$file" -Raw).ReplaceLineEndings() -cne (Get-Content "baseline/src/$file" -Raw).ReplaceLineEndings()){$same=$false}
    }
    if ($same) {
        function Get-ILText($assembly) {
            foreach($type in $assembly.GetTypes()){
                foreach($field in $type.Fields) {
                    if ($field.InitialValue.Length) { [Convert]::ToBase64String($field.InitialValue) }
                }
                foreach($method in $type.Methods){
                    $method.FullName
                    if($method.HasBody){
                        foreach($ins in $method.Body.Instructions){
                            # csc embeds the per-build module GUID in private array field names.
                            $ins.ToString().Replace($assembly.Mvid.ToString('B').ToUpperInvariant(),'{MVID}')
                        }
                    }
                }
            }
        }
        $old=[Mono.Cecil.ModuleDefinition]::ReadModule("$pwd/baseline/BBRussian.dll")
        try {
            $expected=@(Get-ILText $old)
            $actual=@(Get-ILText $module)
            if(($actual -join "\n") -cne ($expected -join "\n")){
                Compare-Object $actual $expected | Select-Object -First 10 | Out-Host
                throw 'IL differs from the Steam-reference build'
            }
            Write-Host "Matched $($actual.Count) signatures, data blocks and IL instructions against v1.0.1"
        }finally{$old.Dispose()}
    } else {Write-Host 'Runtime sources changed since v1.0.1, skipping historical IL comparison'}
}finally{$module.Dispose()}
