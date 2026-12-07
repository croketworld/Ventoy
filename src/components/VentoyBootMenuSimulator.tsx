import React, { useState } from 'react';
import { Cpu, HardDrive, LifeBuoy, Monitor, Network, ShieldCheck, Terminal, Wrench } from 'lucide-react';
import {
  type AppLang,
  type HostOs,
  type SimulatedUsbDrive,
  formatImageSizeMb,
  getDriveLetter
} from '../types/ventoy';
import { LATEST_VENTOY_VERSION } from '../data/localization';

interface VentoyBootMenuSimulatorProps {
  os: HostOs;
  lang: AppLang;
  hostDrives: SimulatedUsbDrive[];
}

type BootScreenMode = 'menu' | 'support_boot' | 'it_repair';

const PIXEL_LOGO_LINES = [
  '  .---.   __     __         _               _              ____           _        _ __        __         _     _ ',
  ' / [U] \\  \\ \\   / /__ _ __ | |_ ___  _   _ | |__  _   _   / ___|_ __ ___ | | _____| |\\ \\      / /__  _ __| | __| |',
  '|  ===  |  \\ \\ / / _ \\ \'_ \\| __/ _ \\| | | || \'_ \\| | | | | |   | \'__/ _ \\| |/ / _ \\ __\\ \\ /\\ / / _ \\| \'__| |/ _` |',
  ' \\_____/    \\ V /  __/ | | | || (_) | |_| || |_) | |_| | | |___| | | (_) |   <  __/ |_ \\ V  V / (_) | |  | | (_| |',
  '             \\_/ \\___|_| |_|\\__\\___/ \\__, ||_.__/ \\__, |  \\____|_|  \\___/|_|\\_\\___|\\__| \\_/\\_/ \\___/|_|  |_|\\__,_|',
  '                                     |___/        |___/       https://croket.tech   |   F8: support.croket.tech'
];

export const VentoyBootMenuSimulator: React.FC<VentoyBootMenuSimulatorProps> = ({
  os,
  lang,
  hostDrives
}) => {
  const isEs = lang === 'es';
  const installedDrives = hostDrives.filter(d => d.isVentoyInstalled);
  const [selectedDriveId, setSelectedDriveId] = useState<string>(installedDrives[0]?.id ?? '');
  const [displayMode, setDisplayMode] = useState<'console' | 'gfxterm'>('console');
  const [screenMode, setScreenMode] = useState<BootScreenMode>('menu');
  const [selectedIndex, setSelectedIndex] = useState(0);

  // Phase 7 Support ISO interactive state
  const [ethernetOnline, setEthernetOnline] = useState(true);
  const [supportCategory, setSupportCategory] = useState('iso-boot-failure');
  const [supportDesc, setSupportDesc] = useState('');
  const [supportEmail, setSupportEmail] = useState('');
  const [submittedTicket, setSubmittedTicket] = useState<string | null>(null);

  // Phase 8 IT Repair interactive state
  const [repairLog, setRepairLog] = useState<string[]>([
    '[OK] CroketWorld IT Repair & Maintenance 2026 Kernel 6.12 LTS booted in RAM (toram)',
    '[OK] Loaded generic NVMe, AHCI, USB3, and Ethernet drivers (e1000e, r8169, virtio_net)'
  ]);

  const activeDrive =
    installedDrives.find(d => d.id === selectedDriveId) ?? installedDrives[0] ?? null;

  const menuEntries = activeDrive?.images ?? [];
  const safeIndex = Math.min(selectedIndex, Math.max(0, menuEntries.length - 1));
  const highlightedImage = menuEntries[safeIndex] ?? null;

  const handleSubmitSupport = (e: React.FormEvent) => {
    e.preventDefault();
    const num = Math.floor(1000 + Math.random() * 8999);
    const code = ethernetOnline ? `CRKW-2026-${num}` : `OFF-2026-${num}`;
    setSubmittedTicket(code);
  };

  const runItTool = (tool: string) => {
    const timestamp = new Date().toLocaleTimeString();
    const outputMap: Record<string, string[]> = {
      smart: [
        `[${timestamp}] smartctl -H /dev/nvme0n1 -> PASSED (Temp: 34°C, Wear: 3%, Spare: 100%)`,
        `[${timestamp}] smartctl -H /dev/sda -> PASSED (Reallocated Sectors: 0)`
      ],
      uefi: [
        `[${timestamp}] efibootmgr -v -> Boot0001* Windows Boot Manager | Boot0002* Ventoy by CroketWorld`,
        `[${timestamp}] chntpw / NTFS partition probe -> Ready for offline SAM & BCD repair.`
      ],
      mem: [
        `[${timestamp}] Memtest86+ quick sweep (16384 MB DDR5-5600) -> 0 errors across 4 passes.`
      ],
      net: [
        `[${timestamp}] ethtool eth0 -> Link detected: yes (1000Mb/s Full Duplex, driver: e1000e)`,
        `[${timestamp}] DHCP IPv4: 192.168.1.48/24 | Gateway: 192.168.1.1 | Ping support.croket.tech: 14ms`
      ]
    };
    setRepairLog(prev => [...prev, ...(outputMap[tool] ?? [])]);
  };

  return (
    <div className="flex h-full flex-col overflow-hidden rounded-lg border border-[#243040] bg-[#070B10]">
      {/* Control Toolbar */}
      <div className="flex flex-wrap items-center justify-between gap-3 border-b border-[#1E2937] bg-[#0E151E] px-4 py-2.5">
        <div className="flex flex-wrap items-center gap-3">
          <span className="flex items-center gap-1.5 font-mono text-xs font-semibold text-cyan-300">
            <Monitor className="h-3.5 w-3.5" />
            {isEs
              ? 'Fases 6, 7 y 8 — Menú Nativo GRUB2 / Ventoy by CroketWorld'
              : 'Phases 6, 7 & 8 — Native GRUB2 / Ventoy by CroketWorld Boot Menu'}
          </span>

          {installedDrives.length > 0 && (
            <select
              value={activeDrive?.id ?? ''}
              onChange={e => {
                setSelectedDriveId(e.target.value);
                setSelectedIndex(0);
              }}
              className="rounded border border-[#243040] bg-[#0B1117] px-2.5 py-1 font-mono text-xs text-slate-200 focus:border-cyan-500 focus:outline-none"
            >
              {installedDrives.map(d => (
                <option key={d.id} value={d.id}>
                  {getDriveLetter(d, os)} — {d.name} ({d.images.length} ISOs)
                </option>
              ))}
            </select>
          )}
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <button
            type="button"
            onClick={() => {
              setScreenMode('menu');
              setDisplayMode(m => (m === 'console' ? 'gfxterm' : 'console'));
            }}
            className="rounded border border-[#243040] bg-[#121A24] px-2.5 py-1 font-mono text-[11px] text-slate-300 transition-colors hover:border-cyan-500/60 hover:text-white"
          >
            F7: {displayMode === 'console' ? 'Console Pixel-Art' : 'GFX Theme'}
          </button>

          <button
            type="button"
            onClick={() => {
              setSubmittedTicket(null);
              setScreenMode('support_boot');
            }}
            className={`flex items-center gap-1 rounded px-2.5 py-1 font-mono text-[11px] font-semibold transition-colors ${
              screenMode === 'support_boot'
                ? 'bg-cyan-500 text-slate-950'
                : 'border border-cyan-500/40 bg-cyan-500/10 text-cyan-300 hover:bg-cyan-500/20'
            }`}
          >
            <LifeBuoy className="h-3.5 w-3.5" />
            F8: {isEs ? 'Soporte (support.croket.tech)' : 'Support (support.croket.tech)'}
          </button>

          <button
            type="button"
            onClick={() => setScreenMode('it_repair')}
            className={`flex items-center gap-1 rounded px-2.5 py-1 font-mono text-[11px] font-semibold transition-colors ${
              screenMode === 'it_repair'
                ? 'bg-emerald-500 text-slate-950'
                : 'border border-emerald-500/40 bg-emerald-500/10 text-emerald-300 hover:bg-emerald-500/20'
            }`}
          >
            <Wrench className="h-3.5 w-3.5" />
            {isEs ? 'Arrancar IT Repair ISO' : 'Boot IT Repair ISO'}
          </button>
        </div>
      </div>

      {/* Main Boot Screen Viewport */}
      <div className="flex-1 overflow-y-auto p-5 font-mono text-xs sm:p-6">
        {screenMode === 'menu' && (
          <div className="mx-auto max-w-5xl space-y-5">
            {/* Phase 6 Header: Pixel-Art Console Banner OR Graphical Theme Banner */}
            {displayMode === 'console' ? (
              <div className="overflow-x-auto rounded border border-[#1E2937] bg-[#04070B] p-4">
                <pre className="text-center text-[9px] leading-tight text-cyan-400 sm:text-[10.5px]">
                  {PIXEL_LOGO_LINES.join('\n')}
                </pre>
              </div>
            ) : (
              <div className="flex items-center justify-between rounded border border-cyan-500/30 bg-gradient-to-r from-[#0B192C] via-[#0E151E] to-[#0B192C] px-5 py-4">
                <div className="flex items-center gap-3">
                  <img
                    src="/assets/aistudio/Logo_44c49070.png"
                    alt="CroketWorld"
                    referrerPolicy="no-referrer"
                    className="h-10 w-10 rounded-full object-cover"
                  />
                  <div>
                    <div className="text-base font-bold text-cyan-300">Ventoy by CroketWorld</div>
                    <div className="text-[11px] text-slate-400">
                      https://croket.tech · UEFI x64 · Secure Boot Enabled
                    </div>
                  </div>
                </div>
                <span className="text-[11px] text-slate-400">
                  v{activeDrive?.ventoyVersion ?? LATEST_VENTOY_VERSION}
                </span>
              </div>
            )}

            {/* GRUB2 Menu Box */}
            <div className="rounded border-2 border-slate-500/70 bg-[#05090F] p-3">
              {menuEntries.length === 0 ? (
                <div className="py-8 text-center text-slate-400">
                  {isEs
                    ? 'No hay archivos ISO en este pendrive. Añade ISOs desde Consola, WinForms o el Catálogo Oficial.'
                    : 'No ISO files found on this USB drive. Add ISOs from Console, WinForms, or Official Catalog.'}
                </div>
              ) : (
                <div className="space-y-1">
                  {menuEntries.map((img, idx) => {
                    const isSelected = idx === safeIndex;
                    const isDefault = activeDrive?.menuConfig.defaultImage === img.relativePath;
                    const hasUnattended = activeDrive?.unattended.some(
                      u => u.imagePath.toLowerCase() === img.relativePath.toLowerCase()
                    );
                    const isItRepair = img.fileName.toLowerCase().includes('it-repair');

                    return (
                      <button
                        key={img.relativePath}
                        type="button"
                        onClick={() => setSelectedIndex(idx)}
                        onDoubleClick={() => {
                          if (isItRepair) setScreenMode('it_repair');
                        }}
                        className={`flex w-full items-center justify-between gap-3 px-3 py-2 text-left transition-colors ${
                          isSelected
                            ? 'bg-slate-200 font-bold text-slate-950'
                            : 'text-slate-200 hover:bg-white/5'
                        }`}
                      >
                        <span className="truncate">
                          {isSelected ? '* ' : '  '}
                          {img.alias || img.fileName}
                          {isDefault ? ' [DEFAULT]' : ''}
                          {hasUnattended ? ' [auto_install]' : ''}
                        </span>
                        <span className={isSelected ? 'text-slate-800' : 'text-slate-500'}>
                          {img.relativePath} ({formatImageSizeMb(img.sizeMb)})
                        </span>
                      </button>
                    );
                  })}
                </div>
              )}
            </div>

            {/* Highlighted entry quick launch */}
            {highlightedImage && (
              <div className="flex flex-wrap items-center justify-between gap-2 rounded border border-[#1E2937] bg-[#0B1117] px-4 py-2.5 text-[11px] text-slate-300">
                <div>
                  <span className="text-slate-500">{isEs ? 'Seleccionada: ' : 'Selected: '}</span>
                  <span className="text-cyan-300">{highlightedImage.alias || highlightedImage.fileName}</span>
                  {activeDrive?.menuConfig.timeoutSec ? (
                    <span className="ml-3 text-amber-300">
                      {isEs
                        ? `Auto-arranque en ${activeDrive.menuConfig.timeoutSec}s`
                        : `Auto-boot in ${activeDrive.menuConfig.timeoutSec}s`}
                    </span>
                  ) : null}
                </div>
                <div className="flex items-center gap-2">
                  <button
                    type="button"
                    onClick={() => setSelectedIndex(i => Math.max(0, i - 1))}
                    className="rounded border border-[#243040] px-2 py-0.5 hover:border-cyan-400"
                  >
                    ↑
                  </button>
                  <button
                    type="button"
                    onClick={() => setSelectedIndex(i => Math.min(menuEntries.length - 1, i + 1))}
                    className="rounded border border-[#243040] px-2 py-0.5 hover:border-cyan-400"
                  >
                    ↓
                  </button>
                  {highlightedImage.fileName.toLowerCase().includes('it-repair') && (
                    <button
                      type="button"
                      onClick={() => setScreenMode('it_repair')}
                      className="rounded bg-emerald-500 px-2.5 py-0.5 font-semibold text-slate-950 hover:bg-emerald-400"
                    >
                      Enter → Boot IT Repair
                    </button>
                  )}
                </div>
              </div>
            )}

            {/* Authentic GRUB2 Footer from menu_text.c + grub.cfg + es_ES/en_US.json */}
            <div className="space-y-1.5 px-1 text-[11px] text-slate-400">
              <div>
                {isEs
                  ? 'Usa las teclas ↑ y ↓ para seleccionar qué entrada está resaltada. Pulsa Enter para arrancar.'
                  : 'Use the ↑ and ↓ keys to select which entry is highlighted. Press Enter to boot.'}
              </div>
              <div className="font-semibold text-cyan-300">
                Ventoy by CroketWorld {activeDrive?.ventoyVersion ?? LATEST_VENTOY_VERSION} UEFI  croket.tech
              </div>
              <div className="text-sky-400">
                {isEs
                  ? 'L:Idioma  F1:Ayuda  F2:Navegar  F3:Lista  F4:Local  F5:Herram.  F6:Ext.  F7:Texto/GUI  F8:Soporte'
                  : 'L:Language  F1:Help  F2:Browse  F3:ListView  F4:Localboot  F5:Tools  F6:ExMenu  F7:Text/GUI  F8:Support'}
              </div>
            </div>
          </div>
        )}

        {/* PHASE 7: Live Bootable .NET 11 Support ISO Console (F8 -> support.croket.tech) */}
        {screenMode === 'support_boot' && (
          <div className="mx-auto max-w-4xl space-y-4">
            <div className="flex flex-wrap items-center justify-between gap-2 border-b border-cyan-500/30 pb-3">
              <div className="text-cyan-300">
                <div className="font-bold">
                  [==USB==] Ventoy by CroketWorld — Boot Support Agent (.NET 11 linux-x64)
                </div>
                <div className="text-[11px] text-slate-400">
                  GRUB2 F8 → loopback /ventoy/croket-support.iso → /opt/croket-support/ventoy2026-support
                </div>
              </div>
              <div className="flex items-center gap-2">
                <button
                  type="button"
                  onClick={() => setEthernetOnline(v => !v)}
                  className="rounded border border-[#243040] bg-[#121A24] px-2.5 py-1 text-[11px] text-slate-300 hover:border-cyan-500"
                >
                  {ethernetOnline ? 'Simular sin Ethernet' : 'Simular Ethernet Online'}
                </button>
                <button
                  type="button"
                  onClick={() => setScreenMode('menu')}
                  className="rounded border border-[#243040] px-2.5 py-1 text-[11px] text-slate-300 hover:text-white"
                >
                  ← {isEs ? 'Volver al menú Ventoy' : 'Back to Ventoy menu'}
                </button>
              </div>
            </div>

            <div className="space-y-1 rounded border border-[#1E2937] bg-[#0B1117] p-3 text-[11px]">
              <div className="text-slate-400">
                [INIT] modprobe e1000e igb r8169 tg3 virtio_net vmxnet3 usbnet cdc_ether r8152
              </div>
              <div className={ethernetOnline ? 'text-emerald-400' : 'text-amber-300'}>
                {ethernetOnline
                  ? '[NET ] Ethernet ONLINE — eth0 (192.168.1.48/24 via DHCP) → https://support.croket.tech/api/v1/reports'
                  : '[NET ] No active IPv4 Ethernet link detected (offline diagnostic bundle fallback enabled).'}
              </div>
              <div className="text-slate-400">
                [HW  ] Board: CroketWorld Workstation UEFI x64 · RAM: 16384 MB · USB:{' '}
                {activeDrive ? `${getDriveLetter(activeDrive, os)} (${activeDrive.name})` : 'Ventoy USB'}
              </div>
            </div>

            {submittedTicket ? (
              <div className="space-y-3 rounded border border-emerald-500/40 bg-emerald-500/10 p-4">
                <div className="flex items-center gap-2 text-sm font-bold text-emerald-300">
                  <ShieldCheck className="h-4 w-4" />
                  {ethernetOnline
                    ? isEs
                      ? `Reporte enviado correctamente a support.croket.tech`
                      : `Report submitted successfully to support.croket.tech`
                    : isEs
                      ? `Paquete de diagnóstico offline generado`
                      : `Offline diagnostic bundle generated`}
                </div>
                <div className="text-xs text-slate-200">
                  Ticket ID: <span className="font-bold text-cyan-300">{submittedTicket}</span>
                </div>
                <div className="text-[11px] text-slate-400">
                  {ethernetOnline
                    ? `POST https://support.croket.tech/api/v1/reports → 201 Created (${supportCategory})`
                    : `Saved /tmp/croket-support-${submittedTicket}.json — upload manually at https://support.croket.tech`}
                </div>
                <button
                  type="button"
                  onClick={() => {
                    setSubmittedTicket(null);
                    setScreenMode('menu');
                  }}
                  className="rounded bg-cyan-500 px-3 py-1.5 font-sans text-xs font-semibold text-slate-950 hover:bg-cyan-400"
                >
                  {isEs ? 'Reiniciar al menú Ventoy by CroketWorld' : 'Return to Ventoy by CroketWorld menu'}
                </button>
              </div>
            ) : (
              <form onSubmit={handleSubmitSupport} className="space-y-3 rounded border border-[#1E2937] bg-[#0B1117] p-4">
                <div>
                  <label className="mb-1 block text-[11px] text-slate-400">
                    {isEs ? 'Categoría del error' : 'Issue category'}
                  </label>
                  <select
                    value={supportCategory}
                    onChange={e => setSupportCategory(e.target.value)}
                    className="w-full rounded border border-[#243040] bg-[#070B10] px-3 py-2 text-xs text-white focus:border-cyan-500 focus:outline-none"
                  >
                    <option value="iso-boot-failure">
                      1. {isEs ? 'Fallo al arrancar imagen ISO' : 'ISO boot failure'}
                    </option>
                    <option value="uefi-secureboot">
                      2. {isEs ? 'Problema de Secure Boot / UEFI' : 'Secure Boot / UEFI issue'}
                    </option>
                    <option value="ventoy-json-unattended">
                      3. {isEs ? 'Error en ventoy.json o auto_install' : 'ventoy.json or auto_install error'}
                    </option>
                    <option value="hardware-usb">
                      4. {isEs ? 'Hardware o pendrive USB no reconocido' : 'Hardware or USB drive issue'}
                    </option>
                  </select>
                </div>

                <div>
                  <label className="mb-1 block text-[11px] text-slate-400">
                    {isEs ? 'Descripción del problema' : 'Problem description'}
                  </label>
                  <textarea
                    rows={3}
                    value={supportDesc}
                    onChange={e => setSupportDesc(e.target.value)}
                    placeholder={
                      isEs
                        ? 'Describe qué ISO estabas arrancando y el error mostrado...'
                        : 'Describe which ISO you were booting and the error shown...'
                    }
                    className="w-full rounded border border-[#243040] bg-[#070B10] px-3 py-2 text-xs text-white placeholder-slate-600 focus:border-cyan-500 focus:outline-none"
                  />
                </div>

                <div>
                  <label className="mb-1 block text-[11px] text-slate-400">
                    {isEs ? 'Email de contacto (opcional)' : 'Contact email (optional)'}
                  </label>
                  <input
                    type="email"
                    value={supportEmail}
                    onChange={e => setSupportEmail(e.target.value)}
                    placeholder="admin@croket.tech"
                    className="w-full rounded border border-[#243040] bg-[#070B10] px-3 py-2 text-xs text-white placeholder-slate-600 focus:border-cyan-500 focus:outline-none"
                  />
                </div>

                <button
                  type="submit"
                  className="rounded bg-cyan-500 px-4 py-2 font-sans text-xs font-semibold text-slate-950 transition-colors hover:bg-cyan-400"
                >
                  {ethernetOnline
                    ? isEs
                      ? 'Enviar reporte a support.croket.tech'
                      : 'Submit report to support.croket.tech'
                    : isEs
                      ? 'Generar código offline'
                      : 'Generate offline bundle'}
                </button>
              </form>
            )}
          </div>
        )}

        {/* PHASE 8: Bundled Default IT Repair & Maintenance ISO Toolkit */}
        {screenMode === 'it_repair' && (
          <div className="mx-auto max-w-4xl space-y-4">
            <div className="flex flex-wrap items-center justify-between gap-2 border-b border-emerald-500/30 pb-3">
              <div>
                <div className="font-bold text-emerald-400">
                  CroketWorld IT Repair & Maintenance 2026 (Default Bundled ISO — Phase 8)
                </div>
                <div className="text-[11px] text-slate-400">
                  /ISO/CroketWorld-IT-Repair-2026.iso · https://croket.tech
                </div>
              </div>
              <button
                type="button"
                onClick={() => setScreenMode('menu')}
                className="rounded border border-[#243040] px-2.5 py-1 text-[11px] text-slate-300 hover:text-white"
              >
                ← {isEs ? 'Volver al menú Ventoy' : 'Back to Ventoy menu'}
              </button>
            </div>

            <div className="grid grid-cols-1 gap-2.5 sm:grid-cols-2 lg:grid-cols-4">
              <button
                type="button"
                onClick={() => runItTool('smart')}
                className="flex flex-col items-start gap-1 rounded border border-[#243040] bg-[#0E151E] p-3 text-left transition-colors hover:border-emerald-500/60"
              >
                <HardDrive className="h-4 w-4 text-emerald-400" />
                <span className="font-semibold text-white">SMART / NVMe Health</span>
                <span className="text-[10px] text-slate-400">smartmontools · nvme-cli · ddrescue</span>
              </button>
              <button
                type="button"
                onClick={() => runItTool('uefi')}
                className="flex flex-col items-start gap-1 rounded border border-[#243040] bg-[#0E151E] p-3 text-left transition-colors hover:border-emerald-500/60"
              >
                <Terminal className="h-4 w-4 text-cyan-400" />
                <span className="font-semibold text-white">UEFI & Windows Boot</span>
                <span className="text-[10px] text-slate-400">efibootmgr · chntpw · testdisk · ntfs-3g</span>
              </button>
              <button
                type="button"
                onClick={() => runItTool('mem')}
                className="flex flex-col items-start gap-1 rounded border border-[#243040] bg-[#0E151E] p-3 text-left transition-colors hover:border-emerald-500/60"
              >
                <Cpu className="h-4 w-4 text-amber-400" />
                <span className="font-semibold text-white">RAM & CPU Stress</span>
                <span className="text-[10px] text-slate-400">memtest86+ · stress-ng · dmidecode</span>
              </button>
              <button
                type="button"
                onClick={() => runItTool('net')}
                className="flex flex-col items-start gap-1 rounded border border-[#243040] bg-[#0E151E] p-3 text-left transition-colors hover:border-emerald-500/60"
              >
                <Network className="h-4 w-4 text-sky-400" />
                <span className="font-semibold text-white">Network & Support</span>
                <span className="text-[10px] text-slate-400">ethtool · iperf3 · nmap · wireguard</span>
              </button>
            </div>

            <div className="rounded border border-[#1E2937] bg-[#04070B] p-4">
              <div className="mb-2 text-[11px] font-semibold text-slate-400">
                {isEs ? 'Consola de diagnóstico IT en vivo:' : 'Live IT diagnostic console:'}
              </div>
              <div className="space-y-1 text-[11px] text-emerald-300">
                {repairLog.map((line, i) => (
                  <div key={i}>{line}</div>
                ))}
              </div>
            </div>
          </div>
        )}
      </div>
    </div>
  );
};
