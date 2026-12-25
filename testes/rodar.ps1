# Roda vários testes ocultos em paralelo: cada item é "nome|argumentos". Vigia o foco durante a execução.
param([string[]]$T, [int]$Max = 110, [string]$Exe = "BRASA_novo.exe", [string]$Mapa = "", [string]$Dados = "")
Add-Type 'using System;using System.Runtime.InteropServices;public static class Fg{[DllImport("user32")]public static extern IntPtr GetForegroundWindow();[DllImport("user32")]public static extern uint GetWindowThreadProcessId(IntPtr h,out uint p);public static uint Pid(){uint p;GetWindowThreadProcessId(GetForegroundWindow(),out p);return p;}}' -EA Ignore
$ps = @{}
foreach ($t in $T) {
    $n, $a = $t.Split('|', 2); Remove-Item "build\t_$n.txt", "build\teste_${n}_dados" -Recurse -EA Ignore
    if ($Mapa -and $a -match '--link') { New-Item -ItemType Directory -Force "build\teste_${n}_dados\youtube" | Out-Null; Copy-Item $Mapa "build\teste_${n}_dados\youtube\" }
    if ($Dados) { New-Item -ItemType Directory -Force "build\teste_${n}_dados" | Out-Null; Copy-Item "$Dados\*" "build\teste_${n}_dados\" -Recurse -Force }
    $ps[$n] = Start-Process ".\$Exe" -ArgumentList "--oculto --marca ${n}_ --relatorio build\t_$n.txt $a" -PassThru
    Start-Sleep -Milliseconds 400
}
$t0 = Get-Date; $roubo = 0; $olhadas = 0
while (($ps.Values | Where-Object { -not $_.HasExited }) -and ((Get-Date) - $t0).TotalSeconds -lt $Max) {
    $fg = [Fg]::Pid(); $olhadas++; if ($ps.Values.Id -contains $fg) { $roubo++ }
    else { $c = Get-CimInstance Win32_Process -Filter "ProcessId=$fg" -EA Ignore; if ($c.Name -eq 'msedgewebview2.exe' -and $c.CommandLine -match 'teste_') { $roubo++ } else { $quem = $c.Name } }
    Start-Sleep -Milliseconds 700
}
foreach ($n in $ps.Keys) { if (-not $ps[$n].HasExited) { "$n : passou do tempo, encerrado"; Stop-Process -Id $ps[$n].Id }; "=== $n (saida $($ps[$n].ExitCode))"; Get-Content "build\t_$n.txt" -EA Ignore; Get-Content "build\teste_${n}_dados\erros.log" -EA Ignore }
"foco tomado por mim: $roubo de $olhadas; programa em primeiro plano: $quem"; Start-Sleep 1
"webview restante: $((Get-CimInstance Win32_Process -Filter "Name='msedgewebview2.exe'" | Where-Object CommandLine -match 'jogo-ritmo' | Measure-Object).Count)"
