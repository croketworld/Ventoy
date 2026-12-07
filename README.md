<p align="center">
  <img src="Ventoy2026/src/Ventoy2026.Cli/Assets/Logo.png" alt="Ventoy 2026 by CroketWorld" width="140" />
</p>

<h1 align="center">Ventoy 2026 by CroketWorld</h1>

<p align="center">
  <strong>Remake moderno multiplataforma de Ventoy en .NET 11 (Windows &amp; Linux) con UX de consola mejorada, gestión de imágenes arrancables y configuración del orden de carga.</strong>
</p>

<p align="center">
  <a href="https://croket.tech">https://croket.tech</a>
</p>

---

## Descripción general

**Ventoy 2026 by CroketWorld** moderniza la experiencia de instalación, actualización y administración de pendrives multiboot de Ventoy mediante una aplicación de consola escrita en **.NET 11 (`net11.0`)**, compatible de forma nativa con **Windows y Linux** y con interfaz bilingüe automática en **Español e Inglés** (según el idioma del sistema o modificable en cualquier momento).

Todas las operaciones destructivas de particionado e inyección del cargador GRUB2/VTOYEFI delegan de forma segura en el motor nativo existente de Ventoy (`/INSTALL/Ventoy2Disk.exe` en Windows e `/INSTALL/Ventoy2Disk.sh` en Linux), mientras que la detección de unidades, el asistente paso a paso, la gestión de imágenes y la persistencia de `/ventoy/ventoy.json` se ejecutan en .NET 11.

---

## Funcionalidades implementadas

### Fase 1 — Consola multiplataforma, instalación y actualización (Completada)
- **Detección automática de idioma (ES/EN)** y cambio instantáneo desde menú o `--lang <es|en>`.
- **Menú principal interactivo** con navegación completa hacia atrás (`[0] ← Volver atrás`) en todas las subpantallas:
  1. `Instalar`
  2. `Actualizar`
  3. `Imágenes ISO y orden del menú de arranque`
  4. `Idioma` (`1. Español`, `2. English`)
  5. `Ayuda` (guía rápida y referencia completa de comandos CLI)
  6. `Salir`
- **Asistente de instalación en 7 pasos:**
  1. Listado de pendrives USB con letra de unidad / dispositivo, nombre, capacidad, etiqueta `(instalado)` si ya tiene Ventoy y opción **Refrescar lista** para detectar pendrives conectados en caliente.
  2. Tipo de partición: **MBR** (por defecto) o **GPT**.
  3. Formato de disco: **exFAT** (por defecto), **NTFS**, **FAT32**, **UDF** y, en Linux, los sistemas de archivos nativos disponibles en el equipo (`ext4`, `ext3`, `ext2`, `Btrfs`, `XFS`).
  4. Tamaño de cluster: **Por defecto** + 15 tamaños (`2 KB` a `512 KB` y `1 MB` a `32 MB`).
  5. **Preservar espacio al final del disco** (`Y/N`, por defecto `N`) admitiendo valores en GB o MB (`1gb`, `512mb`, etc.).
  6. **Alinear partición con 4KB** (`Y/N`, por defecto `Y`).
  7. **Resumen de configuración** y **doble confirmación `Y/N`** de seguridad antes de formatear.
- **Actualización segura:** lista los pendrives con Ventoy ya instalado (conservando las imágenes ISO intactas) y muestra automáticamente la opción **"Actualizar todos"** únicamente cuando hay más de un pendrive con Ventoy conectado.
- **Barra de progreso a color** en consola y soporte de salida estructurada `--json` / `--json-progress`.

### Fase 2 — Imágenes arrancables y orden de carga del menú de Ventoy (Completada)
- **Gestión de archivos de imagen soportados por Ventoy:** `.iso`, `.wim`, `.img`, `.vhd`, `.vhdx`, `.efi`.
- **Copia en streaming a Partition 1** con validación de extensión, verificación de espacio libre, carpeta destino opcional (raíz `/` o subcarpetas como `/ISO`), alias opcional y barra de progreso a color con velocidad en **MB/s**.
- **Editor del orden de carga del menú de Ventoy (`/ventoy/ventoy.json`):**
  - Reordenación exacta de carga (`image_list`): subir, bajar o mover al `#1`.
  - Imagen de arranque por defecto (`VTOY_DEFAULT_IMAGE`).
  - Nombres amigables en el menú (`menu_alias`).
  - Tiempo de espera de auto-arranque en segundos (`VTOY_MENU_TIMEOUT`).
  - Alternar vista del menú entre **Lista (`ListView`)** y **Árbol (`TreeView`)** (`VTOY_DEFAULT_MENU_MODE`).
  - Preservación automática de secciones previas de `ventoy.json` (`theme`, `menu_class`, `persistence`, `auto_install`).
- **Eliminación segura** de imágenes con confirmación `Y/N` y limpieza automática de `/ventoy/ventoy.json`.
- **Vista previa directa** del archivo `/ventoy/ventoy.json` generado.

### Fase 3 — Aplicación de escritorio WinForms sobre la CLI (Completada)
- **Interfaz gráfica moderna en modo oscuro (`Ventoy2026.WinForms` / `net11.0-windows`)** que invoca directamente a `ventoy2026.exe` mediante línea de comandos (`VentoyCliClient`) y parsea en vivo `--json` y `--json-progress`.
- **Única fuente de verdad:** la UI nunca duplica la lógica de particionado ni de `ventoy.json`; muestra en todo momento el comando CLI exacto que está ejecutando.
- **4 vistas limpias:** `1. Instalar` (con vista previa del comando CLI y doble confirmación de seguridad), `2. Actualizar` (con botón condicional `"Actualizar todos"` cuando hay >1 pendrive), `3. Imágenes y Menú` (selector de archivos, subida/bajada/mover al `#1`, marcar por defecto, editar alias, timeout, vista Lista/Árbol y visor modal de `/ventoy/ventoy.json`) y `4. Ayuda / CLI`.
- **Barra de progreso a color personalizada (`ColoredProgressBar`)**, cambio de idioma ES/EN instantáneo, modo `Dry-Run` e icono oficial (`Logo.ico` / `Logo.png`).

---

## Hoja de ruta

| Fase | Estado | Descripción |
| :--- | :--- | :--- |
| **Fase 1** | Completada | Consola interactiva y CLI en .NET 11 (Windows & Linux), instalación en 7 pasos, actualización individual y masiva. |
| **Fase 2** | Completada | Copia de imágenes arrancables al pendrive y configuración del orden de carga y menú de Ventoy (`/ventoy/ventoy.json`). |
| **Fase 3** | Completada | Aplicación de escritorio **WinForms** (`Ventoy2026.WinForms`) que invoca `ventoy2026.exe` mediante línea de comandos (`--json` y `--json-progress`). |
| **Fase 4** | Próxima | Configuración de **instalaciones desatendidas** (`autounattend.xml`, preseed/kickstart/cloud-init mediante `auto_install`). |

---

## Compilación y ejecución (.NET 11)

Requisitos: **.NET 11 SDK** en Windows o Linux.

```bash
cd Ventoy2026
dotnet build Ventoy2026.sln

# Consola interactiva (Windows & Linux)
dotnet run --project src/Ventoy2026.Cli

# Aplicación de escritorio WinForms (Windows)
dotnet run --project src/Ventoy2026.WinForms
```

Para ejecutar directamente la consola interactiva sin escribir en disco (modo simulación):

```bash
dotnet run --project src/Ventoy2026.Cli -- --dry-run
```

---

## Referencia de comandos CLI

```bash
# Listar pendrives USB conectados
ventoy2026 list [--installed-only] [--json]

# Instalar Ventoy en un pendrive
ventoy2026 install --drive E: --partition mbr --fs exfat --cluster 64kb --reserve 1gb --align4k true [--yes] [--dry-run] [--json-progress]
ventoy2026 install --drive /dev/sdb --partition gpt --fs ext4 --align4k true --yes

# Actualizar un pendrive o todos los pendrives con Ventoy instalado
ventoy2026 update --drive E: [--yes] [--json-progress]
ventoy2026 update --all [--yes] [--json-progress]

# Fase 2: Gestionar imágenes arrancables (.iso, .wim, .img, .vhd, .vhdx, .efi)
ventoy2026 images list --drive E: [--json]
ventoy2026 images add --drive E: --file C:\ISOs\ubuntu-24.04.iso --folder ISO --alias "Ubuntu 24.04 LTS" [--dry-run] [--json-progress]
ventoy2026 images remove --drive E: --image /ISO/ubuntu-24.04.iso [--yes]

# Fase 2: Configurar el menú y orden de carga de Ventoy (/ventoy/ventoy.json)
ventoy2026 menu show --drive E: [--json]
ventoy2026 menu order --drive E: --images "/Windows11.iso,/ISO/ubuntu-24.04.iso" --default "/Windows11.iso" --timeout 10 --mode list
ventoy2026 menu alias --drive E: --image /ISO/ubuntu-24.04.iso --alias "Ubuntu 24.04 LTS"

# Opciones globales
ventoy2026 --lang <es|en>
ventoy2026 --help
ventoy2026 --version
```

---

## Estructura del proyecto

```text
├── Ventoy2026/
│   ├── Ventoy2026.sln
│   ├── README.md
│   └── src/
│       ├── Ventoy2026.Core/          # Lógica compartida (.NET 11): detección USB, localización,
│       │                             # puente al motor nativo de Ventoy y gestor de imágenes/ventoy.json
│       ├── Ventoy2026.Cli/           # Consola interactiva, parser/ejecutor CLI y Assets (Logo.ico / Logo.png)
│       └── Ventoy2026.WinForms/      # Aplicación de escritorio WinForms (.NET 11) que invoca ventoy2026.exe por CLI
├── INSTALL/                          # Motor nativo original de Ventoy (Ventoy2Disk.exe / Ventoy2Disk.sh)
└── src/                              # Simulador web interactivo (Consola, WinForms, CLI y visor .NET 11)
```

---

## Licencia y créditos

Basado en el proyecto open-source **Ventoy** (GPL-3.0, ver `COPYING`).  
Remake .NET 11 y experiencia de usuario por **CroketWorld** — [https://croket.tech](https://croket.tech).
