#!/usr/bin/env bash
# setup.sh — создаёт проекты, ставит пакеты, раскладывает файлы.
# Запуск:  ./setup.sh              (без scaffold)
#          ./setup.sh имя_бд       (сразу со scaffold)
set -e
DB="${1:-}"

echo "== Шаблоны и инструменты =="
dotnet new install Avalonia.Templates || true
dotnet tool install --global dotnet-ef || true

echo "== Создание решения =="
dotnet new sln -n Orders
dotnet new webapi -n Server -o Server
dotnet sln add Server/Server.csproj
dotnet new avalonia.app -n Client -o Client
dotnet sln add Client/Client.csproj

echo "== Пакеты сервера =="
( cd Server
  dotnet add package Pomelo.EntityFrameworkCore.MySql
  dotnet add package Microsoft.EntityFrameworkCore.Design
  dotnet add package Swashbuckle.AspNetCore )

echo "== Пакеты клиента =="
( cd Client
  dotnet add package Avalonia.Controls.DataGrid )

echo "== Раскладка моих файлов =="
cp -f files/Server/* Server/
cp -f files/Client/* Client/

if [ -n "$DB" ]; then
  echo "== Scaffold БД ($DB) =="
  ( cd Server
    dotnet ef dbcontext scaffold "Server=192.168.200.35;Port=3306;Database=$DB;User=user01;Password=83328;" Pomelo.EntityFrameworkCore.MySql -o Models -c AppDb -f )
  echo "ГОТОВО. Дальше: замена имён в Program.cs под scaffold, потом dotnet run."
else
  echo "Проекты собраны. Запусти scaffold: ./setup.sh ИМЯ_БД или вручную (см. README)."
fi
