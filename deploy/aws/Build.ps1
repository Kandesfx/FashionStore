param([Parameter(Mandatory)][string]$Destination)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot\..\..").Path
$project = Join-Path $root 'FashionStore'
$stage = Join-Path $Destination 'site'
if(Test-Path -LiteralPath $stage){throw 'Build staging directory must be new.'}
New-Item -Force -ItemType Directory -Path $stage | Out-Null
& msbuild.exe "$project\FashionStore.csproj" /m /nologo /verbosity:minimal /t:Rebuild /p:Configuration=Release /p:Platform=AnyCPU /p:DebugSymbols=false /p:DebugType=None
if($LASTEXITCODE){throw 'Release build failed.'}
# Use the runtime content only. Release builds never copy a developer configuration or database files.
foreach($dir in 'Content','Image','Views','bin'){
    $src=Join-Path $project $dir
    Get-ChildItem $src -File -Recurse | ForEach-Object {
        $rel=$_.FullName.Substring($project.Length+1)
        if($rel -match '^bin\\[^\\]+\.(dll\.config|xml)$' -or $rel -match '^Image\\Uploads\\' -or $rel -match '\.(pdb|md|sql|cs|ps1|bat|bak|user|zip)$' -or $_.Name -like 'Secrets.config*'){return}
        $target=Join-Path $stage $rel
        New-Item -Force -ItemType Directory -Path (Split-Path $target) | Out-Null
        Copy-Item -LiteralPath $_.FullName -Destination $target
    }
}
Copy-Item "$project\Global.asax" $stage
Copy-Item "$root\packages\WebGrease.1.5.2\lib\WebGrease.dll" "$stage\bin"
Copy-Item "$root\packages\Antlr.3.4.1.9004\lib\Antlr3.Runtime.dll" "$stage\bin"
# Always include the runtime Razor compiler shipped by the NuGet package.
if(!(Test-Path "$stage\bin\roslyn\csc.exe")){
    $compiler=Get-ChildItem "$root\packages\Microsoft.CodeDom.Providers.DotNetCompilerPlatform.2.0.1\tools" -Filter csc.exe -Recurse | Sort-Object FullName -Descending | Select-Object -First 1
    if(!$compiler){throw 'Missing Roslyn compiler'}
    Copy-Item $compiler.Directory.FullName "$stage\bin\roslyn" -Recurse
}
[xml]$cfg=Get-Content "$project\Web.config" -Raw -Encoding UTF8
foreach($comment in @($cfg.SelectNodes('//comment()'))){[void]$comment.ParentNode.RemoveChild($comment)}
foreach($cs in $cfg.configuration.connectionStrings.add){
    if($cs.name -eq 'eFashionStoreEntities'){
        $meta=($cs.connectionString -split '(?i)provider connection string=')[0]
        if($meta -notmatch '^metadata=res://' -or $meta -notmatch 'provider=System.Data.SqlClient;'){throw 'Unknown EntityClient format'}
        $cs.connectionString=$meta+'provider connection string="Data Source=__SQL_INSTANCE__;Initial Catalog=eFashionStore;Integrated Security=True;MultipleActiveResultSets=True;App=EntityFramework"'
    }elseif($cs.name -eq 'DefaultConnection'){
        $cs.connectionString='Data Source=__SQL_INSTANCE__;Initial Catalog=eFashionStore;Integrated Security=True;MultipleActiveResultSets=True'
    }else{throw 'Unexpected connection'}
}
foreach($row in $cfg.configuration.appSettings.add){
    if($row.key -notin 'webpages:Version','webpages:Enabled','ClientValidationEnabled','UnobtrusiveJavaScriptEnabled','SePay:OrderPrefix','SmtpPort','SmtpEnableSsl','GHN:BaseUrl','Shipping:DefaultItemWeightGrams','Shipping:OriginProvince','Shipping:OriginDistrict'){$row.value=''}
}
$cfg.configuration.'system.web'.compilation.SetAttribute('debug','false')
$cfg.configuration.'system.web'.customErrors.SetAttribute('mode','RemoteOnly')
$cfg.configuration.'system.web'.httpRuntime.SetAttribute('enableVersionHeader','false')
$cookies=$cfg.CreateElement('httpCookies')
$cookies.SetAttribute('httpOnlyCookies','true')
$cookies.SetAttribute('requireSSL','true')
[void]$cfg.configuration.'system.web'.AppendChild($cookies)
$flag=$cfg.CreateElement('add')
$flag.SetAttribute('key','FashionStore:Production')
$flag.SetAttribute('value','true')
[void]$cfg.configuration.appSettings.AppendChild($flag)
$cfg.Save("$stage\Web.config")
foreach($file in 'bin\FashionStore.dll','Views\web.config','Views\Home\Index.cshtml','Content\admin.css','Image\ao10.jpg','bin\roslyn\csc.exe','bin\EntityFramework.SqlServer.dll','bin\System.Web.Mvc.dll'){
    if(!(Test-Path -LiteralPath "$stage\$file")){throw "Missing $file"}
}
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory($stage,(Join-Path $Destination 'site.zip'))
Write-Host "Release contains $((Get-ChildItem $stage -File -Recurse).Count) runtime files."
