# setup.ps1 — создаёт проекты, ставит пакеты, раскладывает файлы.
# Запуск:  .\setup.ps1               (без scaffold)
#          .\setup.ps1 -Db имя_бд    (сразу со scaffold)

param([string]$Db = "")

Write-Host "== Шаблоны и инструменты ==" -ForegroundColor Cyan
dotnet new install Avalonia.Templates 2>$null
dotnet tool install --global dotnet-ef 2>$null

Write-Host "== Создание решения ==" -ForegroundColor Cyan
dotnet new sln -n Orders
dotnet new webapi -n Server -o Server
dotnet sln add Server/Server.csproj
dotnet new avalonia.app -n Client -o Client
dotnet sln add Client/Client.csproj

Write-Host "== Пакеты сервера ==" -ForegroundColor Cyan
Push-Location Server
dotnet add package Pomelo.EntityFrameworkCore.MySql
dotnet add package Microsoft.EntityFrameworkCore.Design
dotnet add package Swashbuckle.AspNetCore
Pop-Location

Write-Host "== Пакеты клиента ==" -ForegroundColor Cyan
Push-Location Client
dotnet add package Avalonia.Controls.DataGrid
Pop-Location

Write-Host "== Раскладка моих файлов ==" -ForegroundColor Cyan
Copy-Item files/Server/* Server/ -Force
Copy-Item files/Client/* Client/ -Force

if ($Db -ne "") {
    Write-Host "== Scaffold БД ($Db) ==" -ForegroundColor Cyan
    Push-Location Server
    dotnet ef dbcontext scaffold "Server=192.168.200.35;Port=3306;Database=$Db;User=user01;Password=83328;" Pomelo.EntityFrameworkCore.MySql -o Models -c AppDb -f
    Pop-Location
    Write-Host ""
    Write-Host "ГОТОВО. Дальше: в Program.cs замени имена под scaffold (Replace in Files), потом dotnet run." -ForegroundColor Green
} else {
    Write-Host ""
    Write-Host "Проекты собраны. Запусти scaffold: перезапусти '.\setup.ps1 -Db ИМЯ_БД' или вручную (см. README)." -ForegroundColor Yellow
}
