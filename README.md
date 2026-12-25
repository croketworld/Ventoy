<p align="center">
  <img src="Ventoy2026/src/Ventoy2026.Cli/Assets/Logo.png" alt="Ventoy 2026 by CroketWorld" width="140" />
</p>

<h1 align="center">Ventoy 2026 by CroketWorld</h1>

<p align="center"><b><a href="#es">Español</a> · <a href="#en">English</a></b></p>

---

<a id="es"></a>

## Español

[Ventoy](https://github.com/ventoy/Ventoy) prepara un pendrive para arrancar varias imágenes ISO sin formatearlo cada vez. Este repositorio es un **fork no oficial** que le añade una consola nueva y una aplicación de ventana, hechas en .NET 11, para gestionar el pendrive y su menú de arranque.

> [!WARNING]
> Está en desarrollo y no se ha probado con un pendrive real. Instalar Ventoy borra el pendrive entero. Si solo necesitas uno que arranque, usa el [Ventoy original](https://www.ventoy.net/en/index.html).

[Novedades](#es-novedades) · [Capturas](#es-capturas) · [Instalación](#es-instalacion) · [Uso](#es-uso) · [Pruebas](#es-pruebas) · [Estado](#es-estado) · [Licencia](#es-licencia)

<a id="es-novedades"></a>

### Qué añade este fork

- **Consola y órdenes** para Windows y Linux, en español e inglés, con un modo que simula la instalación sin escribir en el disco.
- **Imágenes y menú:** copiar o quitar ISO, cambiar su orden y su nombre, y elegir la que arranca por defecto.
- **Catálogo de ISO oficiales:** Ubuntu, Debian, Fedora, Linux Mint, Arch Linux, Alpine, Clonezilla y SystemRescue, con comprobación SHA-256.
- **Instalaciones desatendidas** de Windows 10 y 11, Ubuntu, Debian y Fedora.
- **Aplicación de ventana** para Windows que usa esas mismas órdenes.
- **Cambios en el menú de arranque:** marca de CroketWorld y una opción de soporte con F8.
- **Web de demostración** para ver cómo funciona sin tocar ningún disco.

El particionado y el arranque siguen siendo los de Ventoy.

<a id="es-capturas"></a>

### Capturas

Estas imágenes son de la **web de demostración**. Los pendrives son inventados y el menú de arranque es una simulación, no una foto de un equipo arrancando.

![Web de demostración en español: menú principal de la consola y tres pendrives simulados](docs/img/demo-consola-es.png)

![Web de demostración en español: simulación del menú de arranque con cuatro imágenes](docs/img/demo-menu-arranque-es.png)

Esta es la salida real de la consola al pedir el catálogo:

```text
> ventoy2026 catalog list --lang es-ES
  [LinuxDesktop] ubuntu-24.04-desktop     Ubuntu 24.04.5 LTS Desktop (5961 MB)
  [LinuxServer ] ubuntu-24.04-server      Ubuntu 24.04.5 LTS Live Server (3891 MB)
  [LinuxServer ] debian-12-netinst        Debian 12 Bookworm Netinst (677 MB)
  [LinuxDesktop] fedora-44-workstation    Fedora 44 Workstation Live (2720 MB)
  [LinuxDesktop] linuxmint-22-cinnamon    Linux Mint 22.3 Cinnamon (2948 MB)
  [LinuxDesktop] archlinux-2026.12        Arch Linux 2026.12.01 (1271 MB)
  [LinuxServer ] alpine-3.25-extended     Alpine Linux Extended (1503 MB)
  [RescueIT    ] clonezilla-live-3.3      Clonezilla Live (503 MB)
  [RescueIT    ] systemrescue-13          SystemRescue (1384 MB)
```

<a id="es-instalacion"></a>

### Requisitos e instalación

Este fork no publica descargas: hay que compilarlo.

- [SDK de .NET 11](https://dotnet.microsoft.com/download), en Windows o Linux.
- Para instalar o actualizar un pendrive, el [paquete oficial de Ventoy](https://github.com/ventoy/Ventoy/releases) descomprimido. La carpeta `INSTALL` de este repositorio no sirve para eso.
- [Node.js](https://nodejs.org/) 22.12 o posterior, solo para la web de demostración.

```bash
git clone https://github.com/croketworld/Ventoy.git
cd Ventoy/Ventoy2026
dotnet build Ventoy2026.sln
dotnet run --project src/Ventoy2026.Cli -- --help
```

Indica dónde está el paquete oficial con la variable `VENTOY_HOME`. En PowerShell:

```powershell
$env:VENTOY_HOME = "C:\ruta\a\ventoy"
```

Para abrir la web de demostración, desde la raíz del repositorio:

```bash
npm install
npm run dev
```

Queda en `http://localhost:3000`.

<a id="es-uso"></a>

### Uso

Sin parámetros, `ventoy2026` abre un asistente. También admite órdenes; estos ejemplos usan `E:` y en Linux sería, por ejemplo, `/dev/sdb`:

```bash
# Ver los pendrives conectados
ventoy2026 list

# Simular una instalación, sin escribir en el disco
ventoy2026 install --drive E: --partition gpt --fs exfat --dry-run

# Copiar una ISO y ponerle nombre
ventoy2026 images add --drive E: --file C:\ISOs\ubuntu.iso --alias "Ubuntu 24.04 LTS"

# Elegir el orden, la imagen por defecto y la espera en segundos
ventoy2026 menu order --drive E: --images "/win11.iso,/ubuntu.iso" --default "/win11.iso" --timeout 10

# Descargar una ISO del catálogo al pendrive
ventoy2026 catalog download --drive E: --ids debian-12-netinst

# Preparar una instalación desatendida
ventoy2026 unattended create --drive E: --image /win11.iso --os win11 --user ana --no-ssh
```

`ventoy2026 --help` muestra todas las opciones. En las instalaciones desatendidas puedes poner tu contraseña con `--password`. Si no, se genera una aleatoria y se muestra una sola vez: apúntala. En Linux, SSH queda activado salvo que añadas `--no-ssh`.

> [!WARNING]
> En Ubuntu, Debian y Fedora, la instalación desatendida puede borrar el disco del equipo sin preguntar. Con `--no-auto-partition`, el instalador pregunta antes cómo repartirlo.

La contraseña se guarda en el pendrive, dentro de la plantilla: en Windows, Debian y Fedora, sin cifrar. Quien tenga el pendrive puede leerla, así que cámbiala después de instalar.

<a id="es-pruebas"></a>

### Compilar y probar

```bash
cd Ventoy2026
dotnet test Ventoy2026.sln
```

Las pruebas usan pendrives simulados. Para la web, desde la raíz: `npm run lint` y `npm run build`.

| Carpeta | Contenido |
| --- | --- |
| `Ventoy2026/src` | Consola, aplicación de ventana, código común y programa de soporte |
| `Ventoy2026/tests` | Pruebas |
| `Ventoy2026/iso-builders` | Guiones para construir las ISO de soporte y reparación |
| `src` | Web de demostración |
| `GRUB2`, `INSTALL` y el resto | Código de Ventoy, con los cambios del menú de arranque |

Para compilar el propio Ventoy, sigue las [instrucciones originales](DOC/BuildVentoyFromSource.txt).

<a id="es-estado"></a>

### Estado y límites

| Parte | Estado |
| --- | --- |
| Consola | Compila y pasa sus pruebas con pendrives simulados |
| Catálogo | Enlaces y huellas comprobados el 25 de diciembre de 2026. Falta probar una descarga completa |
| Aplicación de ventana | Compila. Sin probar |
| Instalar, actualizar y arrancar un pendrive real | Sin probar |
| Menú de arranque y opción F8 | Código escrito. Sin compilar ni probar |
| ISO de soporte y de reparación | Hay guiones para construirlas. Sin probar ni publicar |

- El paquete oficial de Ventoy no incluye los cambios del menú de arranque de este fork.
- En Windows, el instalador de Ventoy no deja elegir la etiqueta ni el tamaño de clúster. En Linux, el clúster se elige con exFAT, NTFS y FAT32.
- La versión 0.0.1.0 es la de desarrollo: no hay ninguna publicada.

<a id="es-licencia"></a>

### Créditos y licencia

Ventoy es obra de [longpanda y sus colaboradores](https://github.com/ventoy/Ventoy). Su web es [ventoy.net](https://www.ventoy.net/en/index.html). [CroketWorld](https://croket.tech) hace los añadidos de este fork, que no tiene relación oficial con ellos.

Se distribuye con licencia GPL-3.0, la misma del original: consulta [COPYING](COPYING). Los componentes de terceros conservan las suyas.

---

<a id="en"></a>

## English

[Ventoy](https://github.com/ventoy/Ventoy) prepares a USB drive to boot several ISO images without reformatting it each time. This repository is an **unofficial fork** that adds a new console and a desktop app, built with .NET 11, to manage the drive and its boot menu.

> [!WARNING]
> This is a work in progress and has not been tested with a real USB drive. Installing Ventoy erases the whole drive. If you just need one that boots, use the [original Ventoy](https://www.ventoy.net/en/index.html).

[What's new](#en-new) · [Screenshots](#en-screenshots) · [Installation](#en-installation) · [Usage](#en-usage) · [Testing](#en-testing) · [Status](#en-status) · [Licence](#en-licence)

<a id="en-new"></a>

### What this fork adds

- **Console and commands** for Windows and Linux, in Spanish and English, with a mode that simulates the installation without writing to the drive.
- **Images and menu:** copy or remove ISOs, change their order and name, and choose the one that boots by default.
- **Catalogue of official ISOs:** Ubuntu, Debian, Fedora, Linux Mint, Arch Linux, Alpine, Clonezilla and SystemRescue, with SHA-256 checks.
- **Unattended installations** of Windows 10 and 11, Ubuntu, Debian and Fedora.
- **Desktop app** for Windows that uses those same commands.
- **Boot menu changes:** CroketWorld branding and a support option on F8.
- **Web demo** to see how it works without touching any drive.

Partitioning and booting are still Ventoy's own.

<a id="en-screenshots"></a>

### Screenshots

These images come from the **web demo**. The USB drives are made up and the boot menu is a simulation, not a picture of a computer booting.

![Web demo in English: the console's main menu and three simulated USB drives](docs/img/demo-consola-en.png)

![Web demo in English: simulated boot menu with four images](docs/img/demo-menu-arranque-en.png)

This is the console's real output when you ask for the catalogue:

```text
> ventoy2026 catalog list --lang en-GB
  [LinuxDesktop] ubuntu-24.04-desktop     Ubuntu 24.04.5 LTS Desktop (5961 MB)
  [LinuxServer ] ubuntu-24.04-server      Ubuntu 24.04.5 LTS Live Server (3891 MB)
  [LinuxServer ] debian-12-netinst        Debian 12 Bookworm Netinst (677 MB)
  [LinuxDesktop] fedora-44-workstation    Fedora 44 Workstation Live (2720 MB)
  [LinuxDesktop] linuxmint-22-cinnamon    Linux Mint 22.3 Cinnamon (2948 MB)
  [LinuxDesktop] archlinux-2026.12        Arch Linux 2026.12.01 (1271 MB)
  [LinuxServer ] alpine-3.25-extended     Alpine Linux Extended (1503 MB)
  [RescueIT    ] clonezilla-live-3.3      Clonezilla Live (503 MB)
  [RescueIT    ] systemrescue-13          SystemRescue (1384 MB)
```

<a id="en-installation"></a>

### Requirements and installation

This fork does not publish any downloads: you need to build it.

- [.NET 11 SDK](https://dotnet.microsoft.com/download), on Windows or Linux.
- To install or update a USB drive, the [official Ventoy package](https://github.com/ventoy/Ventoy/releases), unzipped. The `INSTALL` folder in this repository will not work for that.
- [Node.js](https://nodejs.org/) 22.12 or later, only for the web demo.

```bash
git clone https://github.com/croketworld/Ventoy.git
cd Ventoy/Ventoy2026
dotnet build Ventoy2026.sln
dotnet run --project src/Ventoy2026.Cli -- --help
```

Set the `VENTOY_HOME` variable to the folder with the official package. In PowerShell:

```powershell
$env:VENTOY_HOME = "C:\path\to\ventoy"
```

To open the web demo, from the root of the repository:

```bash
npm install
npm run dev
```

It runs at `http://localhost:3000`.

<a id="en-usage"></a>

### Usage

With no parameters, `ventoy2026` opens a wizard. It also takes commands; these examples use `E:`, which on Linux would be something like `/dev/sdb`:

```bash
# See the connected USB drives
ventoy2026 list

# Simulate an installation, without writing to the drive
ventoy2026 install --drive E: --partition gpt --fs exfat --dry-run

# Copy an ISO and give it a name
ventoy2026 images add --drive E: --file C:\ISOs\ubuntu.iso --alias "Ubuntu 24.04 LTS"

# Choose the order, the default image and the timeout in seconds
ventoy2026 menu order --drive E: --images "/win11.iso,/ubuntu.iso" --default "/win11.iso" --timeout 10

# Download an ISO from the catalogue to the USB drive
ventoy2026 catalog download --drive E: --ids debian-12-netinst

# Prepare an unattended installation
ventoy2026 unattended create --drive E: --image /win11.iso --os win11 --user anna --no-ssh
```

`ventoy2026 --help` lists every option. For unattended installations, you can set your own password with `--password`. Otherwise, a random one is generated and shown only once: write it down. On Linux, SSH is enabled unless you add `--no-ssh`.

> [!WARNING]
> On Ubuntu, Debian and Fedora, the unattended installation can erase the disk of the computer without asking. With `--no-auto-partition`, the installer asks first how to partition it.

The password is saved on the USB drive, inside the template: unencrypted for Windows, Debian and Fedora. Anyone who has the drive can read it, so change it after installing.

<a id="en-testing"></a>

### Building and testing

```bash
cd Ventoy2026
dotnet test Ventoy2026.sln
```

The tests use simulated USB drives. For the web demo, from the root: `npm run lint` and `npm run build`.

| Folder | Contents |
| --- | --- |
| `Ventoy2026/src` | Console, desktop app, shared code and support program |
| `Ventoy2026/tests` | Tests |
| `Ventoy2026/iso-builders` | Scripts to build the support and repair ISOs |
| `src` | Web demo |
| `GRUB2`, `INSTALL` and the rest | Ventoy's code, with the boot menu changes |

To build Ventoy itself, follow the [original instructions](DOC/BuildVentoyFromSource.txt).

<a id="en-status"></a>

### Status and limitations

| Part | Status |
| --- | --- |
| Console | Builds and passes its tests with simulated USB drives |
| Catalogue | Links and hashes checked on 25 December 2026. A full download has not been tested |
| Desktop app | Builds. Not tested |
| Installing, updating and booting a real USB drive | Not tested |
| Boot menu and F8 option | Code written. Not built or tested |
| Support and repair ISOs | There are scripts to build them. Not tested or published |

- The official Ventoy package does not include this fork's boot menu changes.
- On Windows, the Ventoy installer does not let you choose the label or the cluster size. On Linux, you can choose the cluster size with exFAT, NTFS and FAT32.
- Version 0.0.1.0 is the development one: none has been published.

<a id="en-licence"></a>

### Credits and licence

Ventoy is the work of [longpanda and contributors](https://github.com/ventoy/Ventoy). Its website is [ventoy.net](https://www.ventoy.net/en/index.html). [CroketWorld](https://croket.tech) makes the additions in this fork, which has no official connection with them.

It is distributed under the GPL-3.0 licence, the same as the original: see [COPYING](COPYING). Third-party components keep their own licences.
