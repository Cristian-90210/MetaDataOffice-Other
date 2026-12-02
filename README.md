# Metadata Editor

A Windows app (WPF, .NET 8) for editing a file's metadata.

## What it can change

| Field | Files |
|---|---|
| Created, last modified, last accessed dates | any file |
| Author, last modified by, title, company, revision number | Word, Excel, PowerPoint (.docx, .xlsx, .pptx …) |
| Created/modified dates stored inside the document | Word, Excel, PowerPoint |
| Total editing time (hours + minutes) | Word, Excel, PowerPoint |

## Usage

1. Run `MetadataEditor.exe`.
2. Pick a file or drag it onto the window.
3. Edit the values (date format: `dd.MM.yyyy HH:mm:ss`).
4. Click **Aplică modificările** (Apply changes). By default a backup copy `name (backup).ext` is created first.

The file must be closed in Word/Excel/PowerPoint when you save.

> The app's interface is in Romanian.

## Building

Requires the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```powershell
dotnet publish MetadataEditor -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o publish
```

Output: `publish\MetadataEditor.exe` (requires the .NET 8 Desktop Runtime).
