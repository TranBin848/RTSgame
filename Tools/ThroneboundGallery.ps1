# Dot-sourced by RenderThroneboundPage.ps1 -Gallery
function Draw-UnitSprite($unit,$x,$y,$scale,$tick=0,$flip=$false){
    $path=if($unit -eq 'Monk'){'Units/Blue Units/Monk/Idle'}
        elseif($unit -in 'Warrior','Archer','Lancer','Pawn'){"Units/Blue Units/$unit/$($unit)_Idle"}
        else{"Enemy/$unit/$($unit -replace ' ','')_Idle"}
    $im=Read-Texture "Images/Tiny Swords/$path"
    $s=$im.Height
    $frame=[Math]::Floor($tick*($im.Width/$s)/12)
    $size=[int]($scale*$s)
    $state=$g.Save()
    $g.TranslateTransform($x,$y)
    if($flip){$g.ScaleTransform(-1,1)}
    Draw-Texture $im (-$size/2) (-$size/2) $size $size ($frame*$s) 0 $s $s
    $g.Restore($state)
}
Start-Canvas 1280 720
Draw-Forest 1280 720
foreach($x in 185,1095){
    Draw-Actor fir $x 104 1.25
    Draw-Actor fir $x 605 1.25
    Draw-Actor bush $x 364 1.4
}
Draw-Actor fir 385 165 1
Draw-Actor fir 895 165 1
Draw-Actor hall 315 318 1.45
Draw-Actor sheep 207 556 1.3
Draw-Actor gold 318 583 1.4
Draw-Actor wood 402 537 1.25 2
Draw-Actor bush 640 588 1.2
Draw-Actor bush 982 514 1.4
Draw-UnitSprite Monk 456 323 1.4
Draw-UnitSprite Archer 475 424 1.4
Draw-UnitSprite Lancer 549 555 1.2
Draw-UnitSprite Warrior 555 244 1.4
Draw-UnitSprite Shaman 994 295 1.3 0 $true
Draw-UnitSprite Troll 883 364 1.25 0 $true
Draw-UnitSprite Minotaur 787 506 1.25 0 $true
Draw-UnitSprite Skull 729 227 1.4 0 $true
Draw-UnitSprite Gnoll 946 575 1.4 0 $true
Draw-Title 640 54
Save-Canvas play
$sets=[ordered]@{
    ranks=@('Warrior','Lancer','Archer','Monk')
    horde=@('Minotaur','Shaman','Troll','Gnoll','Bear','Skull','Gnome','Lizard','Thief','Spider','Snake','Panda')
}
foreach($id in $sets.Keys){
    $units=$sets[$id]
    $dir="Temp/Itch-$id"
    [IO.Directory]::CreateDirectory("$PWD/$dir") | Out-Null
    $cols=if($id -eq 'ranks'){4}else{6}
    $cell=768/$cols
    $height=if($cols -eq 4){176}else{148}
    for($t=0;$t -lt 12;$t++){
        Start-Canvas 768 ($height*$units.Length/$cols)
        $g.Clear([Drawing.ColorTranslator]::FromHtml('#0D1C28'))
        for($i=0;$i -lt $units.Length;$i++){
            $unit=$units[$i]
            $x=$cell*($i%$cols)
            $y=$height*[Math]::Floor($i/$cols)
            Draw-Plate MenuPanel ($x+4) ($y+4) ($cell-8) ($height-8) '193447'
            Draw-Plate MenuRim ($x+4) ($y+4) ($cell-8) ($height-8) '386070'
            $scale=switch($unit){
                Lancer {.76}
                Troll {.47}
                Minotaur {.59}
                Shaman {.84}
                Lizard {.73}
                Bear {.75}
                Panda {.74}
                default {if($cols -eq 4){1.22}else{.99}}
            }
            $offset=if($unit -eq 'Lancer'){20}else{0}
            Draw-UnitSprite $unit ($x+$cell/2) ($y+($height-26)/2+$offset) $scale $t
            Draw-Label $unit ($x+$cell/2) ($y+$height-28) 24 FFCF75
        }
        $canvas.Save("$PWD/$dir/$($t.ToString('D3')).png",[Drawing.Imaging.ImageFormat]::Png)
        $g.Dispose()
        $canvas.Dispose()
    }
    & "$PSScriptRoot/PackItchClip.ps1" -Frames $dir -Width 768 -Count 12 -Name $id -Delay 10
}
