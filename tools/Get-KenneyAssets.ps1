# Downloads the CC0 Kenney models and sound effects used by the game.
# Source: a pinned commit of the Kenney mirror (each kit's License.txt states CC0 1.0).
$ErrorActionPreference = 'Stop'
$base = 'https://raw.githubusercontent.com/ETdoFresh/kenney.nl/45df48c4d45f8716216b1a9e22df0b69cd9f5932'
$resources = Join-Path $PSScriptRoot '..\game\Assets\_Game\Resources\Kenney'

$sets = @(
    @{ Folder = 'Nature'; Kit = 'kenney_natureKit_2.1'; Title = 'Kenney Nature Kit 2.1'; Page = 'https://kenney.nl/assets/nature-kit';
       Files = 'tree_default','tree_oak','tree_detailed','tree_fat','tree_cone','tree_pineRoundA','tree_pineTallA','rock_largeA','rock_largeC','rock_smallA','rock_smallC','rock_tallA','plant_bush','plant_bushLarge','grass','grass_large','flower_redA','flower_yellowA','mushroom_red','mushroom_redGroup','log','log_stack','stump_round','campfire_stones','tent_smallOpen','fence_simple','fence_gate',
                 'cactus_short','cactus_tall','tree_palm','tree_palmTall','tree_palmBend','tree_pineSmallA','tree_pineTallB','tree_default_fall','tree_oak_fall','tree_simple_dark','tree_cone_dark','rock_tallB','rock_tallC','rock_tallE','rock_largeB','rock_largeD','stone_tallA','stone_tallC','stone_largeA','tent_detailedOpen','canoe','statue_obelisk','lily_large','log_large','mushroom_tanTall','sign','campfire_logs','pot_large','path_stoneCircle' },
    @{ Folder = 'Castle'; Kit = 'castle-kit-1.0'; Source = 'Models'; Textures = 'king','knightBlue','knightRed'; Title = 'Kenney Castle Kit 1.0'; Page = 'https://kenney.nl/assets/castle-kit';
       Files = 'towerSquareBase','towerSquareMid','towerSquareTopRoof','towerSquareRoof','wall','wallHalf','gate','wallCorner','flagBannerShort','flagBlue','knightBlue','knightRed','king','siegeBallista','siegeCatapult' },
    @{ Folder = 'Town'; Kit = 'fantasy-town-kit-1.0'; Title = 'Kenney Fantasy Town Kit 1.0'; Page = 'https://kenney.nl/assets/fantasy-town-kit';
       Files = 'stall','stallRed','stallGreen','stallBench','stallStool','lantern','cart','fence','fenceGate','bannerRed','bannerGreen','fountainRound','pillarWood','planks','chimney' },
    @{ Folder = 'Food'; Kit = 'foodKit_v1.2'; Title = 'Kenney Food Kit 1.2'; Page = 'https://kenney.nl/assets/food-kit';
       Files = 'meatRaw','meatCooked','skewer','skewerVegetables','meatRibs','meatSausage','plate','pot','fryingPan','bread','sandwich','cup','glass','sodaGlass','barrel','cartonSmall','bottleMusterd' }
)

$downloaded = 0
foreach ($set in $sets) {
    $folder = Join-Path $resources $set.Folder
    New-Item -ItemType Directory -Force -Path $folder | Out-Null
    foreach ($name in $set.Files) {
        $target = Join-Path $folder ($name + '.fbx')
        if (Test-Path $target) { continue }
        $src = if ($set.Source) { $set.Source } else { 'Models/FBX%20format' }
        $url = $base + '/' + $set.Kit + '/' + $src + '/' + $name + '.fbx'
        try { Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $target; $downloaded++ }
        catch { Write-Warning "Missing: $url" }
    }
    foreach ($tex in @($set.Textures)) {
        if (-not $tex) { continue }
        $texTarget = Join-Path $folder ($tex + '.png')
        if (-not (Test-Path $texTarget)) { Invoke-WebRequest -UseBasicParsing -Uri ($base + '/' + $set.Kit + '/Models/Textures/' + $tex + '.png') -OutFile $texTarget; $downloaded++ }
    }
    $license = Join-Path $folder 'SOURCE-LICENSE.md'
    $text = "# $($set.Title) (selected files)`n`nAuthor: Kenney ($($set.Page)). License: Creative Commons Zero (CC0 1.0), https://creativecommons.org/publicdomain/zero/1.0/. Commercial use allowed, attribution optional.`n`nDownloaded from the pinned mirror $base/$($set.Kit).`n`nFiles: $($set.Files -join ', ').`n"
    [System.IO.File]::WriteAllText($license, $text, (New-Object System.Text.UTF8Encoding($false)))
}
$soundPacks = @(
    @{ Folder = 'InterfaceSounds'; Kit = 'kenney_interfacesounds'; Title = 'Kenney Interface Sounds 1.0'; Page = 'https://kenney.nl/assets/interface-sounds';
       Files = 'pluck_001','drop_001','confirmation_001','scratch_001' },
    @{ Folder = 'ImpactSounds'; Kit = 'kenney_impactsounds'; Title = 'Kenney Impact Sounds 1.0'; Page = 'https://kenney.nl/assets/impact-sounds';
       Files = 'impactBell_heavy_001','impactPunch_medium_001','impactSoft_heavy_001','footstep_grass_001' }
)

foreach ($pack in $soundPacks) {
    $folder = Join-Path $resources $pack.Folder
    New-Item -ItemType Directory -Force -Path $folder | Out-Null
    foreach ($name in $pack.Files) {
        $target = Join-Path $folder ($name + '.ogg')
        if (Test-Path -LiteralPath $target) { continue }
        Invoke-WebRequest -UseBasicParsing -Uri "$base/$($pack.Kit)/Audio/$name.ogg" -OutFile $target
        $downloaded++
    }
    $license = Join-Path $folder 'SOURCE-LICENSE.md'
    $text = "# $($pack.Title) (selected files)`n`nAuthor: Kenney ($($pack.Page)). License: Creative Commons Zero (CC0 1.0), https://creativecommons.org/publicdomain/zero/1.0/. Commercial use allowed, attribution optional.`n`nSource and original license: $base/$($pack.Kit)/License.txt.`n`nFiles: $($pack.Files -join ', ').`n"
    [System.IO.File]::WriteAllText($license, $text, (New-Object System.Text.UTF8Encoding($false)))
}
Write-Host "Kenney assets ready ($downloaded downloaded)."
