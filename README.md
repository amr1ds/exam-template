# Шаблон «Заказы» — разворачивание через Git

Репозиторий не хранит готовый проект (его собирает скрипт), а хранит:
- `files/` — мои готовые файлы (Program.cs, appsettings.json, App.axaml, MainWindow.*)
- `setup.ps1` / `setup.sh` — скрипт, который создаёт проекты, ставит пакеты и кладёт файлы.

Почему скриптом, а не готовым решением: `dotnet new` создаст проекты под ТУ версию SDK,
что стоит на экзаменационной машине — не будет конфликта версий Avalonia.

---

## ЧАСТЬ А. Сделать ОДИН РАЗ дома (залить в свой Git)

1. Создай пустой репозиторий на github.com — назови, например, `exam-template`.
   **Сделай его PRIVATE** (в appsettings лежит пароль от БД).
2. В этой папке выполни:

```bash
git init
git add .
git commit -m "exam template"
git branch -M main
git remote add origin https://github.com/ТВОЙ_ЛОГИН/exam-template.git
git push -u origin main
```

Проверь, что на github файлы появились. Всё, перестраховка готова.

---

## ЧАСТЬ Б. На экзамене

### 1. Склонировать и собрать

**Windows (Rider, PowerShell):**
```powershell
git clone https://github.com/ТВОЙ_ЛОГИН/exam-template.git
cd exam-template
.\setup.ps1
```

**mac/linux:**
```bash
git clone https://github.com/ТВОЙ_ЛОГИН/exam-template.git
cd exam-template
chmod +x setup.sh
./setup.sh
```

Скрипт сам: создаст `Orders.sln`, `Server`, `Client`, поставит все пакеты и положит мои файлы.

### 2. Узнать имя БД и сделать scaffold

Имя базы посмотри в Rider (окно Database, подключение к `192.168.200.35`, `user01`/`83328`)
или `SHOW DATABASES;`. Затем:

**Вариант с авто-scaffold (проще):** перезапусти скрипт с именем БД —
```powershell
.\setup.ps1 -Db ИМЯ_БД        # Windows
./setup.sh ИМЯ_БД             # mac/linux
```
Он добавит scaffold. (Проекты пересоздадутся — это ок.)

**Или вручную** (в папке `Server`):
```bash
dotnet ef dbcontext scaffold "Server=192.168.200.35;Port=3306;Database=ИМЯ_БД;User=user01;Password=83328;" Pomelo.EntityFrameworkCore.MySql -o Models -c AppDb -f
```

Не забудь вписать `ИМЯ_БД` ещё и в `Server/appsettings.json`.

### 3. Подогнать имена под scaffold

Открой `Server/Models/` — там реальные классы. В `Server/Program.cs` сверху список того,
что менять. Rider: **Ctrl+Shift+R** (Replace in Files). Таблица соответствий — в файле
`README.md` основного комплекта (ExamReady).

### 4. Запуск

```bash
# два терминала, или Compound-конфигурация в Rider
cd Server && dotnet run     # проверь http://localhost:5000/swagger
cd Client && dotnet run
```

---

## Если git недоступен

Тогда работает флешка: на ней лежит папка `ExamReady` с теми же файлами и README —
делаешь руками по шагам оттуда. Пакеты всё равно тянутся из NuGet (нужен интернет).

---

## Если шаблоны Avalonia не ставятся на машине

`dotnet new avalonia.app` упадёт. Тогда:
- создай клиент как обычный проект: `dotnet new console -n Client` не подойдёт;
- проще: попроси, чтобы поставили `dotnet new install Avalonia.Templates`,
  либо заранее держи запасной вариант на флешке с уже сгенерированным Client.
