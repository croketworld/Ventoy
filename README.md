<p align="center">
  <img src="Ventoy2026/src/Ventoy2026.Cli/Assets/Logo.png" alt="Ventoy 2026 by CroketWorld" width="140" />
</p>

<h1 align="center">Ventoy 2026 by CroketWorld</h1>

<p align="center">
  <strong>Remake moderno multiplataforma de Ventoy en .NET 11 (Windows &amp; Linux) con UX de consola mejorada, WinForms, descarga oficial de ISOs, traducciones extensibles, menú GRUB2 personalizado en C, soporte integrado (F8) e ISO de reparación IT de serie.</strong>
</p>

<p align="center">
  <a href="https://croket.tech">https://croket.tech</a> · <a href="https://support.croket.tech">https://support.croket.tech</a>
</p>

---

## Descripción general

**Ventoy 2026 by CroketWorld** moderniza de extremo a extremo la experiencia de instalación, actualización y administración de pendrives multiboot de Ventoy mediante una solución escrita en **.NET 11 (`net11.0` / `net11.0-windows`)**, compatible de forma nativa con **Windows y Linux** y con motor de traducciones extensible (español `es-ES`, inglés `en-GB` y paquetes externos `.json` / `.crkwtranslation`).

Todas las operaciones destructivas de particionado e inyección del cargador GRUB2/VTOYEFI delegan de forma segura en el motor nativo existente de Ventoy (`/INSTALL/Ventoy2Disk.exe` en Windows e `/INSTALL/Ventoy2Disk.sh` en Linux), complementado con una personalización quirúrgica en C/GRUB2 para el menú de arranque nativo (`Ventoy by CroketWorld`, logo pixel-art en consola, `croket.tech` y tecla `F8: Soporte`).

---

## Funcionalidades implementadas (Fases 1 a 8)

### Fase 1 — Consola multiplataforma, instalación y actualización (Completada)
- **Detección automática de idioma (`es-ES` / `en-GB`)** y cambio instantáneo desde menú o `--lang <código>`.
- **Menú principal interactivo** con navegación completa hacia atrás (`[0] ← Volver atrás`) en todas las subpantallas:
  1. `Instalar`
  2. `Actualizar`
  3. `Imágenes ISO y orden del menú de arranque`
  4. `Instalaciones desatendidas (auto_install)`
  5. `Catálogo oficial de ISOs (descargar + ordenar)`
  6. `ISO de reparación IT y Soporte (F8)`
  7. `Idioma y paquetes de traducción (.json / .crkwtranslation)`
  8. `Ayuda` (guía rápida y referencia completa de comandos CLI)
  9. `Salir`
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
- **Única fuente de verdad:** la UI nunca duplica la lógica de particionado, `ventoy.json` ni generación de scripts; muestra en todo momento el comando CLI exacto que está ejecutando.
- **6 vistas limpias:** `1. Instalar`, `2. Actualizar`, `3. Imágenes y Menú`, `4. Desatendida`, `5. Catálogo & Idiomas` y `6. Ayuda / CLI`.
- **Barra de progreso a color personalizada (`ColoredProgressBar`)**, cambio de idioma instantáneo, modo `Dry-Run` e icono oficial (`Logo.ico` / `Logo.png`).

### Fase 4 — Instalaciones desatendidas (`auto_install`) (Completada)
- **Generación nativa de plantillas de instalación desatendida** en `<USB>/ventoy/scripts/` y vinculación automática en el plugin `auto_install` de `/ventoy/ventoy.json`:
  - **Windows 11 / 10 (`autounattend.xml`):** nombre de equipo, usuario local, contraseña, idioma, teclado, zona horaria, clave opcional, omisión de OOBE y **bypass LabConfig** (TPM 2.0, Secure Boot y RAM).
  - **Ubuntu Autoinstall (`user-data` / cloud-init)**, **Debian (`preseed.cfg`)** y **Fedora / RHEL (`ks.cfg` / Kickstart)**.
- Disponible en Consola interactiva, CLI (`ventoy2026 unattended ...`) y pestaña `4. Desatendida` de WinForms.

### Fase 5A — Descarga desde repositorios oficiales de ISOs (Completada)
- **Catálogo oficial** (`IsoCatalogService`) con Ubuntu, Debian, Fedora, Linux Mint, Arch Linux, Alpine, Clonezilla y SystemRescue. Cada entrada lleva el enlace del proyecto, su SHA-256 y la dirección de donde se tomó.
- **Windows 11** se descarga desde la página de Microsoft y se añade con `images add`: Microsoft no da un enlace directo permanente.
- **Las ISO propias** (`CroketWorld-IT-Repair-2026.iso` y `croket-support.iso`) no están publicadas. Aparecen en el catálogo solo si las construyes y las dejas en la carpeta `isos`, junto al programa.
- **Desplegable y lista multi-selección** para descargar múltiples ISOs con **verificación SHA-256 en streaming** y colocarlas en la **posición exacta** deseada dentro de `image_list` en `/ventoy/ventoy.json`.

### Fase 5B — Motor de traducciones extensibles (`.json` y `.crkwtranslation`) (Completada)
- **Más allá de `es-ES` y `en-GB`:** `TranslationPack` y `LocalizationService` descubren y cargan automáticamente idiomas adicionales desde `Ventoy2026/translations/` o cualquier ruta importada por el usuario.
- **Formato dual:** admite archivos estándar `.json` y el formato compacto propietario `.crkwtranslation` (cabecera `CRKW-TRANSLATION/1`, metadatos `@code`, `@name`, `@nativeName`, `@author` y pares `clave = valor`), con fallback automático a `en-GB` / `es-ES`.
- Incluye paquetes de ejemplo listos para usar: `fr-FR.json`, `pt-BR.crkwtranslation` y `de-DE.crkwtranslation`.

### Fase 6 — Personalización quirúrgica en C / GRUB2 (Completada)
- **Modificación mínima y localizada del código C de Ventoy** sin alterar el motor de arranque ni el chainloader:
  - `GRUB2/MOD_SRC/grub-2.04/grub-core/normal/main.c` (`grub_normal_init_page`): dibuja el **logo en pixel-art de CroketWorld por consola**, el título **`Ventoy by CroketWorld`**, la URL **`https://croket.tech`** y el atajo `F8: support.croket.tech` (con cabecera compacta automática en terminales estrechos `< 116` columnas).
  - `GRUB2/MOD_SRC/grub-2.04/grub-core/normal/menu.c`: añade el atajo `GRUB_TERM_KEY_F8` (`'8'`) enlazado a `VTOY_F8_CMD`.
  - `INSTALL/grub/grub.cfg`, `INSTALL/grub/themes/ventoy/theme.txt`, `INSTALL/grub/menu/es_ES.json` y `INSTALL/grub/menu/en_US.json`: branding unificado y etiqueta `F8:Soporte` / `F8:Support` en la barra de teclas.

### Fase 7 — Opción "Soporte" en el menú de Ventoy (`support.croket.tech`) (Completada)
- **Integración nativa con tecla `F8`:** `grub.cfg` define `function ventoy_croket_support`, que arranca vía loopback `/ventoy/croket-support.iso` (con pantalla informativa de respaldo offline si la ISO no está presente).
- **ISO bootable `.NET 11` (`Ventoy2026.SupportIso`):** aplicación de consola self-contained `linux-x64` empaquetada mediante `iso-builders/build-support-iso.sh` sobre kernel mínimo + BusyBox `/init` con **drivers genéricos de Ethernet** (`e1000e`, `igb`, `r8169`, `tg3`, `virtio_net`, `vmxnet3`, `usbnet`, `cdc_ether`, `r8152`, `ax88179_178a`) y cliente DHCP (`udhcpc`).
- Recolecta telemetría diagnóstica de arranque (UEFI/BIOS, DMI, CPU, RAM, discos, red) y envía el reporte directamente a **`https://support.croket.tech/api/v1/reports`**, o guarda un paquete JSON offline en el pendrive si no hay enlace Ethernet.

### Fase 8 — ISO de reparación, mantenimiento y utilidades IT de serie (Completada)
- **`CroketWorld-IT-Repair-2026.iso`** se instala con `ventoy2026 repair install`, el menú interactivo o WinForms cuando está en la carpeta `isos`. Todavía no hay una descarga publicada.
- Incluye guion generador (`iso-builders/build-it-repair-iso.sh`) y arquitectura documentada (`Ventoy2026/docs/PHASE7_AND_8_ISO_ARCHITECTURE.md`) con herramientas de diagnóstico SMART/NVMe, prueba de RAM, reparación de bootloader UEFI/MBR, recuperación de particiones, clonación de discos y acceso directo a la herramienta de soporte `F8`.

---

## Hoja de ruta

| Fase | Estado | Descripción |
| :--- | :--- | :--- |
| **Fase 1** | ✅ Completada | Consola interactiva y CLI en .NET 11 (Windows & Linux), instalación en 7 pasos, actualización individual y masiva. |
| **Fase 2** | ✅ Completada | Copia de imágenes arrancables al pendrive y configuración del orden de carga y menú de Ventoy (`/ventoy/ventoy.json`). |
| **Fase 3** | ✅ Completada | Aplicación de escritorio **WinForms** (`Ventoy2026.WinForms`) que invoca `ventoy2026.exe` mediante línea de comandos (`--json` y `--json-progress`). |
| **Fase 4** | ✅ Completada | **Instalaciones desatendidas** (`auto_install` en `ventoy.json`): generador de `autounattend.xml` (Windows 11/10 + bypass LabConfig), Ubuntu `user-data`, Debian `preseed.cfg` y Fedora/RHEL `ks.cfg`. |
| **Fase 5A** | ✅ Completada | **Descarga de imágenes ISO desde repositorios oficiales:** desplegable y lista multi-selección con verificación SHA-256 e inserción exacta en el menú de Ventoy. |
| **Fase 5B** | ✅ Completada | **Motor de traducciones extensibles:** carga dinámica de idiomas externos en formato `.json` y `.crkwtranslation` más allá de `es-ES` y `en-GB`. |
| **Fase 6** | ✅ Completada | **Personalización quirúrgica en C / GRUB2:** logo pixel-art de CroketWorld por consola, título *Ventoy by CroketWorld* y URL `croket.tech` en el menú nativo. |
| **Fase 7** | ✅ Completada | **Opción "Soporte" (`F8`) en el menú de Ventoy (`support.croket.tech`):** hook en GRUB2 + ISO bootable `.NET 11` (`Ventoy2026.SupportIso`) con drivers genéricos de Ethernet, DHCP y fallback offline. |
| **Fase 8** | ✅ Completada | **ISO de reparación y utilidades IT de serie:** `CroketWorld-IT-Repair-2026.iso`, script constructor e instalación en un clic. |

---

## Compilación y ejecución (.NET 11)

Requisitos: **.NET 11 SDK** en Windows o Linux.

```bash
cd Ventoy2026
dotnet build Ventoy2026.sln
dotnet test Ventoy2026.sln

# Consola interactiva (Windows & Linux)
dotnet run --project src/Ventoy2026.Cli

# Aplicación de escritorio WinForms (Windows)
dotnet run --project src/Ventoy2026.WinForms

# Construir ISOs de Soporte (Fase 7) y Reparación IT (Fase 8) en Linux
./iso-builders/build-support-iso.sh
./iso-builders/build-it-repair-iso.sh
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

# Fase 4: Instalaciones desatendidas (auto_install en /ventoy/ventoy.json)
ventoy2026 unattended list --drive E: [--json]
ventoy2026 unattended create --drive E: --image /Windows11_24H2.iso --os windows11 --hostname KORA-PC --user admin --password "Secret!" --locale es-ES --keyboard es-ES --tz "Romance Standard Time" --bypass-win11 [--dry-run] [--json]
ventoy2026 unattended remove --drive E: --image /Windows11_24H2.iso [--yes] [--json]

# Fase 5A: Catálogo oficial de ISOs (descarga verificada + orden exacto en ventoy.json)
ventoy2026 catalog list [--json]
ventoy2026 catalog download --drive E: --ids ubuntu-24.04-desktop,debian-12-netinst --position top [--dry-run] [--json-progress]

# Fase 5B: Paquetes de traducción (.json y .crkwtranslation)
ventoy2026 lang list [--json]
ventoy2026 lang import --file ./translations/pt-BR.crkwtranslation [--json]
ventoy2026 lang export --code es-ES --out ./es-ES.crkwtranslation

# Fases 7 y 8: ISO de reparación IT de serie + ISO de soporte F8
ventoy2026 repair install --drive E: [--include-support] [--dry-run] [--json-progress]

# Opciones globales
ventoy2026 --lang <es-ES|en-GB|fr-FR|pt-BR|de-DE|...>
ventoy2026 --help
ventoy2026 --version
```

---

## Estructura del proyecto

```text
├── Ventoy2026/
│   ├── Ventoy2026.sln
│   ├── README.md
│   ├── docs/
│   │   └── PHASE7_AND_8_ISO_ARCHITECTURE.md  # Diseño técnico de Soporte (F8) e ISO IT de serie
│   ├── iso-builders/
│   │   ├── build-support-iso.sh              # Constructor de croket-support.iso (.NET 11 + Ethernet)
│   │   └── build-it-repair-iso.sh            # Constructor de CroketWorld-IT-Repair-2026.iso
│   ├── translations/                         # Paquetes externos de idioma (.json y .crkwtranslation)
│   │   ├── fr-FR.json
│   │   ├── pt-BR.crkwtranslation
│   │   └── de-DE.crkwtranslation
│   ├── src/
│   │   ├── Ventoy2026.Core/                  # Lógica compartida (.NET 11): USB, localización extensible,
│   │   │                                     # puente Ventoy, ventoy.json, auto_install y catálogo oficial
│   │   ├── Ventoy2026.Cli/                   # Consola interactiva, parser/ejecutor CLI y Assets (Logo)
│   │   ├── Ventoy2026.WinForms/              # Aplicación de escritorio WinForms (.NET 11) sobre la CLI
│   │   └── Ventoy2026.SupportIso/            # App de consola .NET 11 para la ISO bootable de Soporte (F8)
│   └── tests/
│       └── Ventoy2026.Tests/                 # Suite de tests unitarios xUnit (.NET 11) para Core y CLI
├── GRUB2/MOD_SRC/grub-2.04/grub-core/normal/ # Personalización mínima en C (main.c + menu.c para logo y F8)
├── INSTALL/                                  # Motor nativo de Ventoy + grub.cfg / theme.txt / menús ES-EN
└── src/                                      # Simulador web interactivo (Consola, WinForms, CLI, Boot F8 y código)
```

---

## Licencia y créditos

Basado en el proyecto open-source **Ventoy** (GPL-3.0, ver `COPYING`).  
Remake .NET 11, branding GRUB2 y experiencia de usuario por **CroketWorld** — [https://croket.tech](https://croket.tech) · [https://support.croket.tech](https://support.croket.tech).
