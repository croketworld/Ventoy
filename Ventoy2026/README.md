<p align="center">
  <img src="src/Ventoy2026.Cli/Assets/Logo.png" alt="Ventoy 2026 by CroketWorld" width="128" />
</p>

<h1 align="center">Ventoy 2026 by CroketWorld</h1>

<p align="center">
  <a href="https://croket.tech">https://croket.tech</a> · <strong>.NET 11 (<code>net11.0</code>)</strong> · Windows &amp; Linux
</p>

---

Solución `.NET 11` multiplataforma que moderniza la experiencia de consola y línea de comandos de **Ventoy** delegando de forma segura las operaciones de bajo nivel en el motor nativo (`../INSTALL/Ventoy2Disk.exe` y `../INSTALL/Ventoy2Disk.sh`).

## Estado actual de fases

- **Fase 1 (Completada):** Menú interactivo bilingüe (ES/EN automático), detección de pendrives USB en Windows y Linux, asistente de instalación en 7 pasos (refresco de lista, MBR/GPT por defecto MBR, exFAT/NTFS/FAT32/UDF + sistemas Linux, 16 tamaños de cluster, reserva de espacio `1gb`/`512mb`, alineación 4KB por defecto Sí, resumen y doble confirmación `Y/N`), actualización individual y `"Actualizar todos"` (cuando hay >1 pendrive con Ventoy), botón de volver atrás en todas las subpantallas y barra de progreso a color.
- **Fase 2 (Completada):** Copia en streaming de imágenes arrancables (`.iso`, `.wim`, `.img`, `.vhd`, `.vhdx`, `.efi`) con velocidad en MB/s y barra de progreso a color, eliminación segura y configuración completa del **orden de carga del menú de Ventoy** en `/ventoy/ventoy.json` (`image_list`, `menu_alias`, `VTOY_DEFAULT_IMAGE`, `VTOY_MENU_TIMEOUT` y `VTOY_DEFAULT_MENU_MODE`) preservando plugins previos.
- **Fase 3 (Completada):** Aplicación de escritorio **WinForms** (`Ventoy2026.WinForms`, `net11.0-windows`) que invoca `ventoy2026.exe` mediante `--json` y `--json-progress` con barra de progreso a color, doble confirmación y gestión visual de imágenes y orden de carga.
- **Fase 4 (Próxima):** Configuración guiada de **instalaciones desatendidas** (`auto_install` en `ventoy.json`).

## Compilar y ejecutar

```bash
dotnet build Ventoy2026.sln
dotnet run --project src/Ventoy2026.Cli
dotnet run --project src/Ventoy2026.WinForms
```

Icono incrustado en el ejecutable de Windows: `src/Ventoy2026.Cli/Assets/Logo.ico` (y recurso visual `src/Ventoy2026.Cli/Assets/Logo.png`).

## Comandos CLI principales

```bash
# Descubrimiento de pendrives
ventoy2026 list [--installed-only] [--json]

# Instalación y actualización
ventoy2026 install --drive E: --partition mbr --fs exfat --cluster 64kb --reserve 1gb --align4k true
ventoy2026 update --drive E:
ventoy2026 update --all --yes

# Fase 2: Imágenes arrancables
ventoy2026 images list --drive E: [--json]
ventoy2026 images add --drive E: --file C:\ISOs\ubuntu-24.04.iso --folder ISO --alias "Ubuntu 24.04 LTS" [--json-progress]
ventoy2026 images remove --drive E: --image /ISO/ubuntu-24.04.iso --yes

# Fase 2: Orden de carga y menú de Ventoy (/ventoy/ventoy.json)
ventoy2026 menu show --drive E: [--json]
ventoy2026 menu order --drive E: --images "/Windows11_24H2.iso,/ISO/ubuntu-24.04.iso" --default "/Windows11_24H2.iso" --timeout 10 --mode list
ventoy2026 menu alias --drive E: --image /ISO/ubuntu-24.04.iso --alias "Ubuntu 24.04 LTS"
```
