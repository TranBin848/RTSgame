param([string]$Frames='Temp/ItchClips',[int]$Width=512,[int]$Start=0,[int]$Count=60,[int]$Delay=7,[string]$Name='combat')
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationCore
$encoder=[Windows.Media.Imaging.GifBitmapEncoder]::new()
for($i=$Start;$i -lt $Start+$Count;$i++){
    $file=Join-Path $Frames ('{0:D3}.png' -f $i)
    $image=[Windows.Media.Imaging.BitmapImage]::new()
    $image.BeginInit()
    $image.UriSource=[uri](Resolve-Path $file).Path
    $image.DecodePixelWidth=$Width
    $image.EndInit()
    $palette=[Windows.Media.Imaging.BitmapPalette]::new($image,256)
    $indexed=[Windows.Media.Imaging.FormatConvertedBitmap]::new($image,[Windows.Media.PixelFormats]::Indexed8,$palette,0)
    $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($indexed))
}
# WIC không giữ delay và loop nhất quán. Ghi lại hai extension, giữ nguyên bảng màu và dữ liệu nén.
$stream=[IO.MemoryStream]::new()
$encoder.Save($stream)
$bytes=$stream.ToArray()
$out=[IO.MemoryStream]::new()
$pos=13
if($bytes[10] -band 128){$pos+=3*(2 -shl ($bytes[10] -band 7))}
$out.Write($bytes,0,$pos)
[byte[]]$loop=@(33,255,11)+[Text.Encoding]::ASCII.GetBytes('NETSCAPE2.0')+@(3,1,0,0,0)
$out.Write($loop)
$written=0
while($pos -lt $bytes.Length){
    $begin=$pos
    $type=$bytes[$pos++]
    if($type -eq 59){$out.WriteByte(59);break}
    if($type -eq 33){
        if($bytes[$pos++] -eq 249){$pos+=6;continue}
    }elseif($type -eq 44){
        $out.Write([byte[]]@(33,249,4,4,$Delay,0,0,0))
        $written++
        $pos+=9
        $flags=$bytes[$pos-1]
        if($flags -band 128){$pos+=3*(2 -shl ($flags -band 7))}
        $pos++
    }else{throw "Unexpected GIF block $type"}
    while($bytes[$pos]){$pos+=1+$bytes[$pos]}
    $pos++
    $out.Write($bytes,$begin,($pos-$begin))
}
if($written -ne $Count -or $out.Length -gt 3000000){throw "Frames $written, bytes $($out.Length). Reduce width or count."}
[IO.File]::WriteAllBytes("$PWD/Marketing/Thronebound/$Name.gif",$out.ToArray())
$out.Length
$out.Dispose()
$stream.Dispose()
