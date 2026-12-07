import React from 'react';
import type { AppLang } from '../types/ventoy';

interface RoadmapViewProps {
  lang: AppLang;
}

export const RoadmapView: React.FC<RoadmapViewProps> = ({ lang }) => {
  const isEs = lang === 'es';

  const phases = [
    {
      num: '01',
      status: isEs ? 'Implementada' : 'Implemented',
      statusTone: 'text-emerald-400',
      title: isEs ? 'Consola multiplataforma .NET 11 (Windows & Linux)' : 'Cross-Platform .NET 11 Console (Windows & Linux)',
      desc: isEs
        ? 'Menú interactivo bilingüe (ES/EN automático), detección de pendrives USB con estado "(instalado)", asistente de instalación en 7 pasos con refresco, MBR/GPT, exFAT/NTFS/FAT32/UDF y formatos Linux, 16 tamaños de cluster, reserva de espacio GB/MB, alineación 4KB, doble confirmación Y/N, actualización individual o "Actualizar todos", barra de progreso a color y modo CLI completo delegando de forma segura al motor nativo de Ventoy.'
        : 'Bilingual interactive console (auto ES/EN), USB drive detection with "(installed)" tag, 7-step install wizard with live refresh, MBR/GPT, exFAT/NTFS/FAT32/UDF plus native Linux filesystems, 16 cluster sizes, GB/MB reserved space, 4KB alignment, double Y/N confirmation, single or conditional "Update all", colored progress bar, and full CLI arguments delegating safely to the native Ventoy engine.'
    },
    {
      num: '02',
      status: isEs ? 'Implementada' : 'Implemented',
      statusTone: 'text-emerald-400',
      title: isEs ? 'Gestor de imágenes ISO y orden de carga del menú de Ventoy' : 'ISO Image Manager & Ventoy Boot Menu Load Order',
      desc: isEs
        ? 'Copia en streaming de imágenes arrancables (.iso, .wim, .img, .vhd, .vhdx, .efi) con barra de progreso a color y velocidad en MB/s, eliminación segura y editor completo de /ventoy/ventoy.json (image_list para orden exacto de carga, menu_alias, VTOY_DEFAULT_IMAGE, VTOY_MENU_TIMEOUT y ListView/TreeView) preservando plugins previos, tanto en menú interactivo como vía CLI.'
        : 'Streaming copy of bootable images (.iso, .wim, .img, .vhd, .vhdx, .efi) with colored progress bar and MB/s speed, safe removal, and full /ventoy/ventoy.json editor (image_list exact load order, menu_alias, VTOY_DEFAULT_IMAGE, VTOY_MENU_TIMEOUT, and ListView/TreeView) preserving existing plugins across both interactive console and CLI.'
    },
    {
      num: '03',
      status: isEs ? 'Implementada' : 'Implemented',
      statusTone: 'text-emerald-400',
      title: isEs ? 'Aplicación de escritorio WinForms sobre la CLI' : 'WinForms Desktop UI Driving the CLI',
      desc: isEs
        ? 'Aplicación WinForms en modo oscuro (.NET 11, Ventoy2026.WinForms) que invoca ventoy2026.exe mediante ArgumentList con --json y --json-progress, manteniendo una única fuente de verdad para Instalar (con doble confirmación), Actualizar, Imágenes ISO y Orden del menú de Ventoy.'
        : 'Dark-mode WinForms desktop app (.NET 11, Ventoy2026.WinForms) invoking ventoy2026.exe via ArgumentList with --json and --json-progress, keeping a single source of truth for Install (with double confirmation), Update, ISO Images, and Ventoy Boot Order.'
    },
    {
      num: '04',
      status: isEs ? 'Implementada' : 'Implemented',
      statusTone: 'text-emerald-400',
      title: isEs ? 'Configurador de instalaciones desatendidas (auto_install)' : 'Unattended Installation Profile Builder (auto_install)',
      desc: isEs
        ? 'Generación guiada de plantillas Windows 11/10 (autounattend.xml con omisión opcional de TPM/SecureBoot/RAM), Ubuntu Autoinstall (cloud-init user-data), Debian (preseed.cfg) y Fedora/RHEL Kickstart (ks.cfg) guardadas en /ventoy/scripts/ y vinculadas automáticamente en /ventoy/ventoy.json (auto_install), disponible en consola, CLI y WinForms.'
        : 'Guided generation of Windows 11/10 (autounattend.xml with optional TPM/SecureBoot/RAM bypass), Ubuntu Autoinstall (cloud-init user-data), Debian (preseed.cfg), and Fedora/RHEL Kickstart (ks.cfg) saved under /ventoy/scripts/ and linked in /ventoy/ventoy.json (auto_install) across Console, CLI, and WinForms.'
    },
    {
      num: '05A',
      status: isEs ? 'Implementada' : 'Implemented',
      statusTone: 'text-emerald-400',
      title: isEs ? 'Descarga de imágenes ISO desde repositorios oficiales' : 'Official OS Repository ISO Downloader',
      desc: isEs
        ? 'Catálogo integrado mediante desplegable y lista multi-selección para descargar imágenes oficiales (Windows, Ubuntu, Debian, Fedora, Mint, Arch, Clonezilla, SystemRescue) con verificación de integridad SHA-256 e inyección directa en el pendrive respetando el orden deseado del menú de Ventoy.'
        : 'Built-in dropdown and multi-select catalog to download official OS ISO images (Windows, Ubuntu, Debian, Fedora, Mint, Arch, Clonezilla, SystemRescue) with SHA-256 verification and direct insertion onto the USB drive in the exact desired Ventoy boot menu order.'
    },
    {
      num: '05B',
      status: isEs ? 'Implementada' : 'Implemented',
      statusTone: 'text-emerald-400',
      title: isEs ? 'Motor de traducciones extensibles (.json y .crkwtranslation)' : 'Extensible Translations Engine (.json & .crkwtranslation)',
      desc: isEs
        ? 'Arquitectura de localización extensible más allá de es-ES y en-GB que carga automáticamente idiomas externos desde /translations/ en formato .json y .crkwtranslation (incluye fr-FR.json, pt-BR.crkwtranslation y de-DE.crkwtranslation), además de importar/exportar desde CLI y UI.'
        : 'Extensible localization engine going beyond built-in es-ES and en-GB by dynamically loading external packs from /translations/ in .json and .crkwtranslation formats (ships with fr-FR.json, pt-BR.crkwtranslation, de-DE.crkwtranslation) plus CLI/UI import & export.'
    },
    {
      num: '06',
      status: isEs ? 'Implementada' : 'Implemented',
      statusTone: 'text-emerald-400',
      title: isEs ? 'Branding en C / GRUB2 en el menú de arranque de Ventoy' : 'Minimal C / GRUB2 Branding in Ventoy Boot Menu',
      desc: isEs
        ? 'Modificación quirúrgica de GRUB2 (normal/main.c, normal/menu.c, grub.cfg y theme.txt) para mostrar en el menú de arranque el logo de CroketWorld en pixel-art por consola junto al título "Ventoy by CroketWorld" y la URL croket.tech.'
        : 'Surgical GRUB2 customization (normal/main.c, normal/menu.c, grub.cfg, and theme.txt) rendering the CroketWorld console pixel-art logo, "Ventoy by CroketWorld" title, and croket.tech URL directly inside the native Ventoy boot menu.'
    },
    {
      num: '07',
      status: isEs ? 'Implementada' : 'Implemented',
      statusTone: 'text-emerald-400',
      title: isEs ? 'Opción Soporte en el menú de Ventoy (support.croket.tech)' : 'Built-in Support Menu Entry (support.croket.tech)',
      desc: isEs
        ? 'Tecla F8 (Soporte) integrada en GRUB2 menu.c/grub.cfg junto al proyecto .NET 11 Ventoy2026.SupportIso y el script build-support-iso.sh con drivers genéricos de Ethernet y DHCP para enviar reportes de error directamente a support.croket.tech (con respaldo offline).'
        : 'F8 (Support) hotkey integrated in GRUB2 menu.c/grub.cfg paired with the .NET 11 Ventoy2026.SupportIso console app and build-support-iso.sh using generic Ethernet drivers and DHCP to submit error reports to support.croket.tech (with offline fallback).'
    },
    {
      num: '08',
      status: isEs ? 'Implementada' : 'Implemented',
      statusTone: 'text-emerald-400',
      title: isEs ? 'ISO de serie de reparación, mantenimiento y utilidades IT' : 'Bundled Default IT Repair & Maintenance ISO',
      desc: isEs
        ? 'ISO propia CroketWorld-IT-Repair-2026.iso incluida de serie (instalable vía CLI/Consola/WinForms + script build-it-repair-iso.sh) con herramientas SMART/NVMe, particionado, rescate Windows/UEFI, Memtest86+, utilidades de red y acceso directo a Soporte.'
        : 'Bundled default CroketWorld-IT-Repair-2026.iso (installable via CLI/Console/WinForms + build-it-repair-iso.sh) packing SMART/NVMe checks, partitioning, Windows/UEFI boot rescue, Memtest86+, network tools, and direct Support escalation.'
    }
  ];

  return (
    <div className="h-full overflow-y-auto rounded-lg border border-[#243040] bg-[#0E151E] p-6 sm:p-8">
      <div className="max-w-3xl space-y-8">
        <div className="space-y-2 border-b border-[#243040] pb-6">
          <div className="text-xs font-medium text-cyan-400">
            Ventoy 2026 by CroketWorld · https://croket.tech
          </div>
          <h2 className="text-2xl font-bold tracking-tight text-white">
            {isEs ? 'Arquitectura y Hoja de Ruta' : 'Architecture & Roadmap'}
          </h2>
          <p className="text-sm leading-relaxed text-slate-400">
            {isEs
              ? 'El proyecto separa Ventoy2026.Core (detección de discos, localización y puente seguro hacia el código nativo de Ventoy en /INSTALL) de Ventoy2026.Cli (menú interactivo y argumentos CLI con salida JSON preparada para WinForms).'
              : 'The solution separates Ventoy2026.Core (drive discovery, localization, and safe bridge to native Ventoy binaries in /INSTALL) from Ventoy2026.Cli (interactive TUI and JSON-enabled CLI ready for WinForms).'}
          </p>
        </div>

        <div className="divide-y divide-[#1E2937]">
          {phases.map(p => (
            <div key={p.num} className="py-5 first:pt-0">
              <div className="flex flex-wrap items-baseline justify-between gap-2">
                <h3 className="text-base font-semibold text-white">
                  {p.num}. {p.title}
                </h3>
                <span className={`font-mono text-xs font-medium ${p.statusTone}`}>{p.status}</span>
              </div>
              <p className="mt-2 text-sm leading-relaxed text-slate-400">{p.desc}</p>
            </div>
          ))}
        </div>
      </div>
    </div>
  );
};
