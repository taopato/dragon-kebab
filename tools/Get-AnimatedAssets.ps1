# Downloads the CC0 animated models (Quaternius) and copies the Kenney Mini Characters / Car Kit models.
# Quaternius files come from a pinned commit of a public mirror; every pack's License.txt there is CC0 1.0.
$ErrorActionPreference = 'Stop'
$repo = 'beep2bleep/FreeAssetsByKenneyNLandQuaternius'
$sha = 'dea756baf3b3a4889d8c245e456a4791f961578a'
$base = "https://raw.githubusercontent.com/$repo/$sha/FreeModels%20by%20Quaternius%5BPatreon%5D"
$res = Join-Path $PSScriptRoot '..\game\Assets\_Game\Resources'
$utf8 = New-Object System.Text.UTF8Encoding($false)

$quaternius = @(
    @{ Folder = 'Animated'; Pack = 'Characters%20and%20Animals/Monster%20Pack%20Animated%20-%20Aug%202018'; Title = 'Monster Pack Animated (Aug 2018)'; Files = 'Dragon' },
    @{ Folder = 'Animated'; Pack = 'Characters%20and%20Animals/Dinosaur%20Animated%20Pack%20-%20Dec%202018'; Title = 'Dinosaur Animated Pack (Dec 2018)'; Files = 'Velociraptor','Trex' },
    @{ Folder = 'Animated'; Pack = 'Characters%20and%20Animals/Knight%20Character%20Animated%20%20-%20Jul%202018'; Title = 'Knight Character Animated (Jul 2018)'; Files = 'KnightCharacter' },
    @{ Folder = 'Weapons'; Pack = 'Medieval/Medieval%20Weapons%20Pack%20-%20Sept%202018'; Title = 'Medieval Weapons Pack (Sept 2018)'; Files = 'Axe_Small','Sword','Axe_Double','Sword_Golden' }
)

$notes = @{}
foreach ($set in $quaternius) {
    $folder = Join-Path $res $set.Folder
    New-Item -ItemType Directory -Force -Path $folder | Out-Null
    foreach ($name in $set.Files) {
        $target = Join-Path $folder ($name + '.fbx')
        if (-not (Test-Path $target)) { Invoke-WebRequest -UseBasicParsing -Uri "$base/$($set.Pack)/FBX/$name.fbx" -OutFile $target }
    }
    if (-not $notes.ContainsKey($set.Folder)) { $notes[$set.Folder] = @() }
    $notes[$set.Folder] += "- Quaternius, $($set.Title): $($set.Files -join ', ').fbx"
}

# Kenney Mini Characters and Car Kit: the same CC0 files Repair Town ships (downloaded from kenney.nl, see its SOURCE-LICENSE.md).
$rt = 'C:\EvArkadasimProje\GitHubRepos\RepairTownTycoon\game\Assets\_Game\Resources'
$mini = Join-Path $res 'Animated'
$cars = Join-Path $res 'Cars'
New-Item -ItemType Directory -Force -Path $cars | Out-Null
if (Test-Path $rt) {
    foreach ($n in 'character-male-a','character-male-b','character-male-c','character-male-d','character-male-e','character-male-f','character-female-a','character-female-b','character-female-c','character-female-d','character-female-e','character-female-f') {
        $t = Join-Path $mini "$n.fbx"
        if (-not (Test-Path $t)) { Copy-Item (Join-Path $rt "MiniCharacters\$n.fbx") $t }
    }
    if (-not (Test-Path (Join-Path $mini 'colormap.png'))) { Copy-Item (Join-Path $rt 'MiniCharacters\colormap.png') (Join-Path $mini 'colormap.png') }
    foreach ($n in 'sedan','taxi','suv','van','hatchbackSports','delivery') {
        $t = Join-Path $cars "$n.fbx"
        if (-not (Test-Path $t)) { Copy-Item (Join-Path $rt "KenneyCars\$n.fbx") $t }
    }
}

$animText = @"
# Animated characters (selected files)

License for every file here: Creative Commons Zero (CC0 1.0), https://creativecommons.org/publicdomain/zero/1.0/. Commercial use allowed, attribution optional.

Quaternius (https://quaternius.com), downloaded from the pinned public mirror https://github.com/$repo/tree/${sha} (the pack License.txt states CC0 1.0):
$($notes['Animated'] -join "`n")

Kenney Mini Characters (https://kenney.nl/assets/mini-characters, Kenney, CC0 1.0): character-male-a..f, character-female-a..f and colormap.png, copied from the Repair Town project where the official ZIP was downloaded on 10 October 2026.
"@
[System.IO.File]::WriteAllText((Join-Path $mini 'SOURCE-LICENSE.md'), $animText, $utf8)

$weaponText = @"
# Weapons (selected files)

License: Creative Commons Zero (CC0 1.0), https://creativecommons.org/publicdomain/zero/1.0/.

Quaternius (https://quaternius.com), downloaded from the pinned public mirror https://github.com/$repo/tree/${sha}:
$($notes['Weapons'] -join "`n")
"@
[System.IO.File]::WriteAllText((Join-Path $res 'Weapons\SOURCE-LICENSE.md'), $weaponText, $utf8)

$carText = @"
# Kenney Car Kit (selected files)

Author: Kenney (https://kenney.nl/assets/car-kit). License: Creative Commons Zero (CC0 1.0), https://creativecommons.org/publicdomain/zero/1.0/.
Files: sedan, taxi, suv, van, hatchbackSports, delivery (.fbx), copied from the Repair Town project's Kenney Car Kit download.
"@
[System.IO.File]::WriteAllText((Join-Path $cars 'SOURCE-LICENSE.md'), $carText, $utf8)
Write-Host 'Animated assets ready.'
