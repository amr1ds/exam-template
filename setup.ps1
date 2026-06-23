# setup.ps1 -- creates projects, adds packages, copies template files.
# Usage:  .\setup.ps1               (no scaffold)
#         .\setup.ps1 -Db dbname    (with scaffold)

param([string]$Db = "")

Write-Host "== Templates and tools ==" -ForegroundColor Cyan
dotnet new install Avalonia.Templates 2>$null
dotnet tool install --global dotnet-ef 2>$null

Write-Host "== Create solution ==" -ForegroundColor Cyan
dotnet new sln -n Orders
dotnet new webapi -n Server -o Server
dotnet sln add Server/Server.csproj
dotnet new avalonia.app -n Client -o Client
dotnet sln add Client/Client.csproj

Write-Host "== Server packages ==" -ForegroundColor Cyan
Push-Location Server
dotnet add package Pomelo.EntityFrameworkCore.MySql
dotnet add package Microsoft.EntityFrameworkCore.Design
dotnet add package Swashbuckle.AspNetCore
Pop-Location

Write-Host "== Client packages ==" -ForegroundColor Cyan
Push-Location Client
dotnet add package Avalonia.Controls.DataGrid
Pop-Location

Write-Host "== Copy template files ==" -ForegroundColor Cyan
Copy-Item files/Server/* Server/ -Force
Copy-Item files/Client/* Client/ -Force

if ($Db -ne "") {
    Write-Host "== Scaffold DB ($Db) ==" -ForegroundColor Cyan
    Push-Location Server
    dotnet ef dbcontext scaffold "Server=192.168.200.35;Port=3306;Database=$Db;User=user01;Password=83328;" Pomelo.EntityFrameworkCore.MySql -o Models -c AppDb -f
    Pop-Location
    Write-Host "DONE. Next: rename names in Program.cs (Replace in Files), then dotnet run." -ForegroundColor Green
} else {
    Write-Host "Projects ready. Run scaffold: .\setup.ps1 -Db DBNAME  (or manually, see README)." -ForegroundColor Yellow
}
