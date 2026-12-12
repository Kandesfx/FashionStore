param(
    [Parameter(Mandatory)][string]$Bucket,
    [Parameter(Mandatory)][ValidatePattern('^[a-f0-9]{40}-[0-9]+-[0-9]+$')][string]$Release,
    [Parameter(Mandatory)][ValidatePattern('^[a-f0-9]{64}$')][string]$Digest
)
$ErrorActionPreference='Stop'
$ProgressPreference='SilentlyContinue'
$homeDir='C:\FashionStore'
$pack="$homeDir\$Release.zip"
$stage="$homeDir\releases\$Release"
$status='Failed'
$old=$null
$siteName='FashionStore'
$changed=$false
$port=8123
function Confirm-Application([string]$Origin){
    foreach($path in '/','/Product','/Account/Login','/Account/Register'){
        $page=Invoke-WebRequest -Uri ($Origin+$path) -UseBasicParsing -TimeoutSec 70
        if ($page.StatusCode -ne 200 -or $page.Content.Length -lt 600 -or ($path -eq '/Product' -and $page.Content -notmatch 'Product/Details')){throw "Unexpected page: $path"}
    }
}
try{
    Import-Module WebAdministration
    if (Test-Path $stage){throw 'This release already exists'}
    $sql=(Get-Content "$homeDir\sql-instance.txt" -Raw).Trim()
    $siteHost=(Get-Content "$homeDir\hostname.txt" -Raw).Trim()
    Read-S3Object -BucketName $Bucket -Key "releases/$Release.zip" -File $pack -Region ap-southeast-1 | Out-Null
    if ((Get-FileHash $pack -Algorithm SHA256).Hash -ne $Digest){throw 'Checksum mismatch'}
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [IO.Compression.ZipFile]::ExtractToDirectory($pack,$stage)
    $configPath=Join-Path $stage Web.config
    $web=[IO.File]::ReadAllText($configPath)
    if(($web.Split([string[]]@('__SQL_INSTANCE__'),[StringSplitOptions]::None).Length -ne 3) -or (Test-Path "$stage\Secrets.config")){throw 'Invalid package'}
    [IO.File]::WriteAllText($configPath,$web.Replace('__SQL_INSTANCE__',$sql))
    if(Test-Path "$homeDir\Secrets.config"){Copy-Item "$homeDir\Secrets.config" "$stage\Secrets.config"}
    New-Item -ItemType Junction -Path "$stage\Image\Uploads" -Target "$homeDir\uploads" | Out-Null
    # Stage on loopback before switching the live site's document root.
    if(Test-Path IIS:\Sites\FashionStorePreview){Remove-Website -Name FashionStorePreview}
    New-Website -Name FashionStorePreview -ApplicationPool $siteName -IPAddress 127.0.0.1 -Port $port -PhysicalPath $stage | Out-Null
    try{
        Confirm-Application "http://127.0.0.1:$port"
    }finally{Remove-Website -Name FashionStorePreview}
    if (Test-Path IIS:\Sites\FashionStore){
        $old=(Get-Item IIS:\Sites\FashionStore).physicalPath
        Set-ItemProperty IIS:\Sites\FashionStore -Name physicalPath -Value $stage
    }else{
        New-Website -Name $siteName -ApplicationPool $siteName -HostHeader $siteHost -Port 80 -PhysicalPath $stage | Out-Null
        New-WebBinding -Name $siteName -Protocol http -IPAddress 127.0.0.1 -Port 8124
    }
    $changed=$true
    if((Get-Website -Name $siteName).State -ne 'Started'){Start-Website $siteName}
    Confirm-Application 'http://127.0.0.1:8124'
    Set-Content "$homeDir\current-release.txt" $Release -Encoding ASCII
    $status='Healthy'
}catch{
    $_ | Out-String | Add-Content "$homeDir\publish.log"
    if ($changed -and $old){Set-ItemProperty IIS:\Sites\FashionStore -Name physicalPath -Value $old}
    elseif ($changed){Stop-Website $siteName}
    throw
}finally{
    if(Test-Path -LiteralPath $pack){Remove-Item -LiteralPath $pack -Force}
    Write-S3Object -BucketName $Bucket -Key "status/$Release.txt" -Content $status -Region ap-southeast-1 | Out-Null
}
Write-Output $status