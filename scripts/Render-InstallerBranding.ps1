param([Parameter(Mandatory=$true)][string]$OutputDirectory)
$ErrorActionPreference='Stop'
# Run with Windows PowerShell -STA: this exports existing WPF vectors; it performs no UI automation.
Add-Type -AssemblyName PresentationCore,PresentationFramework,WindowsBase
$projectRoot=Split-Path -Parent $PSScriptRoot
[IO.Directory]::CreateDirectory($OutputDirectory)|Out-Null
$stream=[IO.File]::OpenRead((Join-Path $projectRoot 'src/FileForge.Desktop/Assets/Branding/Branding.xaml'))
try{$resources=[Windows.Markup.XamlReader]::Load($stream)}finally{$stream.Dispose()}
$logo=$resources['FileForgeLogo']
function Render([int]$Width,[int]$Height,[int]$LogoSize,[string]$Name){
 $visual=New-Object Windows.Media.DrawingVisual
 $context=$visual.RenderOpen()
 $context.DrawRectangle([Windows.Media.Brushes]::White,$null,(New-Object Windows.Rect(0,0,$Width,$Height)))
 $bounds=$logo.Drawing.Bounds
 $ratio=$bounds.Width/$bounds.Height
 $drawWidth=[double]$LogoSize
 $drawHeight=$drawWidth/$ratio
 if($drawHeight -gt $LogoSize){$drawHeight=[double]$LogoSize;$drawWidth=$drawHeight*$ratio}
 $context.DrawImage($logo,(New-Object Windows.Rect((($Width-$drawWidth)/2),(($Height-$drawHeight)/2),$drawWidth,$drawHeight)))
 $context.Close()
 $bitmap=New-Object Windows.Media.Imaging.RenderTargetBitmap($Width,$Height,96,96,[Windows.Media.PixelFormats]::Pbgra32)
 $bitmap.Render($visual)
 $encoder=New-Object Windows.Media.Imaging.BmpBitmapEncoder
 $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
 $output=[IO.File]::Create((Join-Path $OutputDirectory $Name))
 try{$encoder.Save($output)}finally{$output.Dispose()}
}
Render 164 314 132 'welcome.bmp'
Render 150 57 42 'header.bmp'