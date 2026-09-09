$ErrorActionPreference='Stop'
$log=Join-Path $PSScriptRoot 'dev-install-check-result.tmp'
try {
 $dev=[IO.Path]::GetFullPath((Join-Path $env:LOCALAPPDATA 'NovaX-Dev'))
 if($dev-ne([IO.Path]::GetFullPath($env:LOCALAPPDATA)+'\NovaX-Dev')){throw 'Unexpected target'}
 Get-CimInstance Win32_Process | Where-Object {($_.Name -in @('NovaX.exe','msedgewebview2.exe') -and ($_.ExecutablePath -like "$dev\*" -or $_.CommandLine -like "*$dev*")) -or ($_.Name-eq'NovaX_Setup_DEV.exe' -and $_.ExecutablePath-eq(Join-Path $PSScriptRoot 'dev_publish/NovaX_Setup_DEV.exe'))} | ForEach-Object {Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue}
 Start-Sleep -Seconds 1
 if(Test-Path -LiteralPath $dev){if((Get-Item -LiteralPath $dev).Attributes-band[IO.FileAttributes]::ReparsePoint){throw 'Linked target'};Remove-Item -LiteralPath $dev -Recurse -Force}
 'DEV installation deleted completely'|Set-Content $log
 Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
 $setup=Start-Process (Join-Path $PSScriptRoot 'dev_publish/NovaX_Setup_DEV.exe') -PassThru
 Start-Sleep -Seconds 3
 $root=[Windows.Automation.AutomationElement]::RootElement
 $cond=[Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ProcessIdProperty,$setup.Id)
 $w=$root.FindFirst([Windows.Automation.TreeScope]::Children,$cond)
 $button=$w.FindFirst([Windows.Automation.TreeScope]::Descendants,[Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::AutomationIdProperty,'btnMainAction'))
 $button.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
 $exe=Join-Path $dev 'bin/NovaX.exe';$fresh=Join-Path $PSScriptRoot 'NovaX/bin/publish_release/NovaX.exe'
 for($n=0;$n-lt90;$n++){Start-Sleep -Seconds 1;if((Test-Path $exe)-and(Get-FileHash $exe).Hash-eq(Get-FileHash $fresh).Hash){break}}
 if(!(Test-Path $exe)-or(Get-FileHash $exe).Hash-ne(Get-FileHash $fresh).Hash){throw 'Installed executable does not match fresh payload'}
 ('Installed SHA256: '+(Get-FileHash $exe).Hash)|Add-Content $log
 $process=Get-Process NovaX -ErrorAction SilentlyContinue | Where-Object {$_.Path-eq$exe}|Select-Object -First 1
 if(!$process){$process=Start-Process $exe -PassThru}
 Start-Sleep -Seconds 8
 $cond=[Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ProcessIdProperty,$process.Id)
 $w=$root.FindFirst([Windows.Automation.TreeScope]::Children,$cond)
 if(!$w){throw 'Installed application window not found'}
 ('Running: '+$process.Path+' | '+$w.Current.Name)|Add-Content $log
 $elements=$w.FindAll([Windows.Automation.TreeScope]::Descendants,[Windows.Automation.Condition]::TrueCondition)
 $elements|ForEach-Object { $_.Current.AutomationId+' | '+$_.Current.Name }|Add-Content $log
} catch {('ERROR: '+$_.Exception.Message)|Add-Content $log}
