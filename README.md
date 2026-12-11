# Ejderha Kebapçısı (çalışma adı)

Idle arcade + hafif kule savunması. Unity 6000.6.5f1, URP, portre. Tasarım ve takip: `C:\EvArkadasimProje\GitHubRepos\EJDERHA_KEBAPCISI_PROJE.md`.

- Unity projesi: `game/` (sahne `Assets/_Game/Scenes/Main.unity` boştur; oyun `Game.Boot` ile koddan kurulur).
- İlk kurulum / ayar değişikliği: `Unity.exe -batchmode -quit -projectPath game -executeMethod DragonKebab.EditorTools.ProjectSetup.Run`
- Modeller: `tools/Get-KenneyAssets.ps1` (Kenney, CC0).
- Yazı tipleri: Titan One ve Inter Black, SIL Open Font License 1.1 (`game/Assets/_Game/Resources/Fonts/OFL-*.txt`).
- Windows test + otomatik oynatma + ekran görüntüsü: `tools/play.sh <ad> [--setup] [--nobuild] -- --fresh --autoplay --timescale 3 --shot "@SHOTS@\\01.png@60" --quit-after 61`
- Geliştirici bayrakları: `--fresh --autoplay --mute --unlock-all --timescale N --money N --player x,z --weapon 0-3 --hurt N --spawn Tür,x,z --wave-at saniye --boss --lang tr|en --zoom N --shot yol@saniye --quit-after saniye`
- Animasyonlu modeller: `powershell -File tools/Get-AnimatedAssets.ps1`, ardından `tools/play.sh <ad> --setup`
