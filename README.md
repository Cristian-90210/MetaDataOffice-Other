# Metadata Editor

Aplicație Windows (WPF, .NET 8) pentru modificarea metadatelor unui fișier.

## Ce poate modifica

| Câmp | Fișiere |
|---|---|
| Data creării, ultima modificare, ultima accesare | orice fișier |
| Autor, modificat ultima dată de, titlu, companie, număr revizie | Word, Excel, PowerPoint (.docx, .xlsx, .pptx …) |
| Datele creării/modificării din document | Word, Excel, PowerPoint |
| Timp total de editare (ore + minute) | Word, Excel, PowerPoint |

## Utilizare

1. Pornește `MetadataEditor.exe`.
2. Alege un fișier sau trage-l în fereastră.
3. Modifică valorile (format dată: `zz.ll.aaaa hh:mm:ss`).
4. Apasă **Aplică modificările**. Implicit se creează o copie de rezervă `nume (backup).ext`.

Fișierul trebuie să fie închis în Word/Excel/PowerPoint în momentul salvării.

## Compilare

Necesită [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```powershell
dotnet publish MetadataEditor -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o publish
```

Rezultatul: `publish\MetadataEditor.exe` (necesită .NET 8 Desktop Runtime).
