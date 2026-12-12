param([Parameter(Mandatory)][string]$Bucket)
$ErrorActionPreference='Stop'
$schema=[IO.File]::ReadAllText((Resolve-Path "$PSScriptRoot\..\..\FashionStore\Migrations\eFashionStore_FullSetup.sql"))
# Exclude the two example accounts from the published seed.
$clean=[regex]::Replace($schema,'(?ms)^-- 2\. [^\r\n]*admin & testuser[^\r\n]*\r?\n.*?(?=^-- 3\. [^\r\n]*Category)','')
if($clean -eq $schema -or $clean -match '(?i)INSERT\s+INTO\s+\[dbo\]\.\[User\]|testuser'){throw 'Unknown seed layout'}
$tmp=[IO.Path]::GetTempFileName()
try{
    [IO.File]::WriteAllText($tmp,$clean,(New-Object Text.UTF8Encoding($false)))
    aws s3 cp $tmp "s3://$Bucket/setup/schema.sql" --only-show-errors
    if($LASTEXITCODE){throw 'SQL upload failed'}
    foreach($name in 'Initialize.ps1','Publish.ps1'){
        aws s3 cp "$PSScriptRoot\$name" "s3://$Bucket/setup/$name" --only-show-errors
        if($LASTEXITCODE){throw 'Setup upload failed'}
    }
}finally{Remove-Item -LiteralPath $tmp -Force}