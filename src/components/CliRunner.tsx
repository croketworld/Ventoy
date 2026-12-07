import React, { useEffect, useRef, useState } from 'react';
import {
  CLUSTER_OPTIONS,
  SAMPLE_LOCAL_IMAGES,
  type AppLang,
  type BootImageItem,
  type FileSystemType,
  type HostOs,
  type InstallConfig,
  type PartitionStyle,
  type SimulatedUsbDrive,
  type UnattendedConfig,
  type UnattendedOsFamily,
  type VentoyMenuConfig,
  buildNativeBackendCommand,
  buildNativeUpdateCommand,
  buildUnattendedScriptPath,
  buildVentoyJsonPreview,
  extractFileName,
  formatImageSizeMb,
  generateUnattendedScript,
  getAvailableFileSystems,
  getDriveLetter,
  isSupportedImageFile,
  normalizeVentoyPath,
  parseReservedSpaceToMb
} from '../types/ventoy';
import { LATEST_VENTOY_VERSION, STRINGS } from '../data/localization';
import { BUILTIN_AND_SAMPLE_TRANSLATION_PACKS, OFFICIAL_ISO_CATALOG } from '../data/officialCatalog';

interface CliLine {
  id: number;
  text: string;
  tone?: 'default' | 'cmd' | 'success' | 'warn' | 'error' | 'cyan' | 'muted';
}

interface CliRunnerProps {
  os: HostOs;
  lang: AppLang;
  hostDrives: SimulatedUsbDrive[];
  onDriveInstalled: (driveId: string, config: InstallConfig) => void;
  onDrivesUpdated: (driveIds: string[]) => void;
  onUpdateDriveImagesAndMenu: (
    driveId: string,
    images: BootImageItem[],
    menuConfig: VentoyMenuConfig
  ) => void;
  onUpdateDriveUnattended: (driveId: string, unattended: UnattendedConfig[]) => void;
}

function tokenizeCommand(input: string): string[] {
  const tokens: string[] = [];
  const regex = /"([^"]*)"|'([^']*)'|(\S+)/g;
  let match: RegExpExecArray | null;
  while ((match = regex.exec(input)) !== null) {
    tokens.push(match[1] ?? match[2] ?? match[3]);
  }
  return tokens;
}

export const CliRunner: React.FC<CliRunnerProps> = ({
  os,
  lang,
  hostDrives,
  onDriveInstalled,
  onDrivesUpdated,
  onUpdateDriveImagesAndMenu,
  onUpdateDriveUnattended
}) => {
  const t = STRINGS[lang];
  const [commandInput, setCommandInput] = useState('');
  const [lines, setLines] = useState<CliLine[]>([
    {
      id: 1,
      tone: 'cyan',
      text: `${t.appTitle} — CLI Mode (${t.appUrl})`
    },
    {
      id: 2,
      tone: 'muted',
      text:
        lang === 'es'
          ? 'Escribe un comando de ventoy2026 (list, install, update, images, menu, unattended) o elige un ejemplo rápido.'
          : 'Type a ventoy2026 command (list, install, update, images, menu, unattended) or pick a quick example.'
    }
  ]);
  const [runningPct, setRunningPct] = useState<number | null>(null);
  const [runningStage, setRunningStage] = useState<string>('');
  const endRef = useRef<HTMLDivElement>(null);
  const nextId = useRef(10);

  useEffect(() => {
    endRef.current?.scrollIntoView({ behavior: 'smooth' });
  }, [lines, runningPct]);

  const appendLines = (newLines: Omit<CliLine, 'id'>[]) => {
    setLines(prev => [
      ...prev,
      ...newLines.map(l => ({ ...l, id: nextId.current++ }))
    ]);
  };

  const sampleVentoyDrive = hostDrives.find(d => d.isVentoyInstalled) ?? hostDrives[0];
  const sampleDriveId = sampleVentoyDrive
    ? getDriveLetter(sampleVentoyDrive, os)
    : os === 'windows'
      ? 'E:'
      : '/dev/sdb';

  const quickCommands = [
    'ventoy2026 list',
    'ventoy2026 catalog list',
    `ventoy2026 catalog download --drive ${sampleDriveId} --ids fedora-41-workstation,clonezilla-live-3.2 --position top`,
    'ventoy2026 lang list',
    `ventoy2026 repair install --drive ${sampleDriveId} --include-support`,
    `ventoy2026 menu show --drive ${sampleDriveId}`
  ];

  const findDrive = (driveArg: string, installedOnly = false): SimulatedUsbDrive | undefined => {
    const norm = driveArg.toLowerCase().replace(/:$/, '');
    const pool = installedOnly ? hostDrives.filter(d => d.isVentoyInstalled) : hostDrives;
    return pool.find(d => getDriveLetter(d, os).toLowerCase().replace(/:$/, '') === norm);
  };

  const runCommand = (raw: string) => {
    const trimmed = raw.trim();
    if (!trimmed || runningPct !== null) return;

    const promptPrefix = os === 'windows' ? 'PS C:\\Ventoy2026> ' : 'root@linux:~/Ventoy2026# ';
    appendLines([{ tone: 'cmd', text: `${promptPrefix}${trimmed}` }]);
    setCommandInput('');

    const tokens = tokenizeCommand(trimmed);
    if (tokens.length === 0) return;

    const first = tokens[0].toLowerCase();
    const args = first === 'ventoy2026' || first === './ventoy2026' || first === 'ventoy2026.exe'
      ? tokens.slice(1)
      : tokens;

    if (args.length === 0 || args[0] === '--help' || args[0] === '-h' || args[0] === 'help') {
      appendLines([
        { tone: 'cyan', text: `${t.appTitle} (${t.appUrl})` },
        { text: 'Usage: ventoy2026 <list|install|update|images|menu|unattended> [options]' },
        { tone: 'muted', text: '  list [--installed-only] [--json]' },
        { tone: 'muted', text: '  install --drive <E:|/dev/sdb> [--partition mbr|gpt] [--fs exfat|ntfs|fat32|udf|...] [--cluster default|2kb..32mb] [--reserve 1gb|512mb] [--align4k true|false] [--yes]' },
        { tone: 'muted', text: '  update --drive <E:|/dev/sdb> | --all [--yes] [--json-progress]' },
        { tone: 'muted', text: '  images list --drive <E:|/dev/sdb> [--json]' },
        { tone: 'muted', text: '  images add --drive <E:|/dev/sdb> --file <path.iso> [--folder ISO] [--alias "Name"] [--json-progress]' },
        { tone: 'muted', text: '  images remove --drive <E:|/dev/sdb> --image </file.iso> [--yes]' },
        { tone: 'muted', text: '  menu show --drive <E:|/dev/sdb> [--json]' },
        { tone: 'muted', text: '  menu order --drive <E:|/dev/sdb> --images "/a.iso,/b.iso" [--default "/a.iso"] [--timeout 10] [--mode list|tree]' },
        { tone: 'muted', text: '  menu alias --drive <E:|/dev/sdb> --image </a.iso> --alias "Friendly Name"' },
        { tone: 'muted', text: '  unattended list --drive <E:|/dev/sdb> [--json]' },
        { tone: 'muted', text: '  unattended create --drive <E:|/dev/sdb> --image </win11.iso> --os <win11|win10|ubuntu|debian|fedora> [--hostname CROKET-PC] [--user croket] [--locale es-ES]' },
        { tone: 'muted', text: '  unattended remove --drive <E:|/dev/sdb> --image </win11.iso> [--yes]' },
        { tone: 'muted', text: '  catalog list [--category windows|linux|rescue|croket] [--json]' },
        { tone: 'muted', text: '  catalog download --drive <E:|/dev/sdb> --ids <id1,id2> [--position top|bottom] [--folder ISO]' },
        { tone: 'muted', text: '  lang list [--json] | lang import --file <pack.json|.crkwtranslation>' },
        { tone: 'muted', text: '  repair install --drive <E:|/dev/sdb> [--include-support]' }
      ]);
      return;
    }

    if (args[0] === '--version' || args[0] === '-v' || args[0] === 'version') {
      appendLines([{ tone: 'success', text: `${t.appTitle} — v8.0.0 (.NET 11) — ${t.appUrl}` }]);
      return;
    }

    const cmd = args[0].toLowerCase();
    const hasFlag = (f: string) => args.some(a => a.toLowerCase() === f);
    const getVal = (f: string) => {
      const idx = args.findIndex(a => a.toLowerCase() === f);
      return idx >= 0 && idx + 1 < args.length ? args[idx + 1] : undefined;
    };

    if (cmd === 'list') {
      const installedOnly = hasFlag('--installed-only');
      const jsonMode = hasFlag('--json');
      const list = installedOnly ? hostDrives.filter(d => d.isVentoyInstalled) : hostDrives;

      if (jsonMode) {
        const payload = list.map(d => ({
          devicePath: os === 'windows' ? `\\\\.\\PhysicalDrive${d.winPhyDrive}` : d.linuxPath,
          driveLetterOrMount: getDriveLetter(d, os),
          name: d.name,
          sizeGb: d.sizeGb,
          isVentoyInstalled: d.isVentoyInstalled,
          installedVentoyVersion: d.ventoyVersion,
          imageCount: d.images.length
        }));
        appendLines([{ tone: 'muted', text: JSON.stringify(payload, null, 2) }]);
        return;
      }

      if (list.length === 0) {
        appendLines([{ tone: 'warn', text: installedOnly ? t.updateNone : t.noDrivesFound }]);
        return;
      }

      appendLines(
        list.map((d, i) => ({
          text: `  ${i + 1}. ${getDriveLetter(d, os)} - ${d.name} (${d.sizeGb} GB)${d.isVentoyInstalled ? ` (${t.installedTag} v${d.ventoyVersion}, ${d.images.length} ISOs)` : ''}`
        }))
      );
      return;
    }

    // ===== PHASE 2: images list | add | remove =====
    if (cmd === 'images' || cmd === 'image') {
      const sub = args[1]?.toLowerCase();
      const driveArg = getVal('--drive') || getVal('-d');
      if (!driveArg) {
        appendLines([{ tone: 'error', text: lang === 'es' ? 'Error: falta --drive <E:|/dev/sdb>.' : 'Error: missing --drive <E:|/dev/sdb>.' }]);
        return;
      }
      const target = findDrive(driveArg, true);
      if (!target) {
        appendLines([{ tone: 'error', text: lang === 'es' ? `No se encontró un pendrive con Ventoy en '${driveArg}'.` : `No Ventoy USB drive found at '${driveArg}'.` }]);
        return;
      }

      if (sub === 'list' || sub === 'ls') {
        if (hasFlag('--json')) {
          const payload = target.images.map((img, i) => ({
            orderIndex: i + 1,
            relativePath: img.relativePath,
            fileName: img.fileName,
            sizeMb: img.sizeMb,
            alias: img.alias ?? null,
            isDefault: target.menuConfig.defaultImage === img.relativePath
          }));
          appendLines([{ tone: 'muted', text: JSON.stringify(payload, null, 2) }]);
          return;
        }
        if (target.images.length === 0) {
          appendLines([{ tone: 'warn', text: t.imgListEmpty }]);
          return;
        }
        appendLines(
          target.images.map((img, i) => ({
            text: `  #${i + 1} ${img.relativePath} (${formatImageSizeMb(img.sizeMb)})${img.alias ? ` — "${img.alias}"` : ''}${target.menuConfig.defaultImage === img.relativePath ? ` [${t.imgDefaultBadge}]` : ''}`
          }))
        );
        return;
      }

      if (sub === 'add' || sub === 'copy') {
        const fileArg = getVal('--file') || getVal('--source');
        if (!fileArg) {
          appendLines([{ tone: 'error', text: 'Error: missing --file <path.iso>.' }]);
          return;
        }
        if (!isSupportedImageFile(fileArg)) {
          appendLines([{ tone: 'error', text: t.imgUnsupportedExt }]);
          return;
        }
        const folderArg = (getVal('--folder') || getVal('--dest') || '').replace(/\\/g, '/').replace(/^\/+|\/+$/g, '');
        const aliasArg = getVal('--alias');
        const jsonProgress = hasFlag('--json-progress');

        const fileName = extractFileName(fileArg);
        const relPath = folderArg ? normalizeVentoyPath(`${folderArg}/${fileName}`) : normalizeVentoyPath(fileName);
        if (target.images.some(img => img.relativePath.toLowerCase() === relPath.toLowerCase())) {
          appendLines([{ tone: 'error', text: t.imgAlreadyExists }]);
          return;
        }

        const matchedSample = SAMPLE_LOCAL_IMAGES.find(s => s.fileName.toLowerCase() === fileName.toLowerCase());
        const sizeMb = matchedSample?.sizeMb ?? 2340;

        const steps = [
          { pct: 25, stage: `${t.imgAddStageCopy}: ${fileName} (149.2 MB/s)` },
          { pct: 60, stage: `${t.imgAddStageCopy}: ${fileName} (162.8 MB/s)` },
          { pct: 92, stage: t.imgAddStageJson },
          { pct: 100, stage: t.stageDone }
        ];
        let idx = 0;
        setRunningPct(steps[0].pct);
        setRunningStage(steps[0].stage);
        if (jsonProgress) appendLines([{ tone: 'muted', text: JSON.stringify({ Percentage: steps[0].pct, Stage: steps[0].stage }) }]);

        const timer = window.setInterval(() => {
          idx += 1;
          if (idx < steps.length) {
            setRunningPct(steps[idx].pct);
            setRunningStage(steps[idx].stage);
            if (jsonProgress) appendLines([{ tone: 'muted', text: JSON.stringify({ Percentage: steps[idx].pct, Stage: steps[idx].stage }) }]);
          } else {
            window.clearInterval(timer);
            setRunningPct(null);
            setRunningStage('');
            const newItem: BootImageItem = { relativePath: relPath, fileName, sizeMb, alias: aliasArg };
            onUpdateDriveImagesAndMenu(target.id, [...target.images, newItem], target.menuConfig);
            appendLines([{ tone: 'success', text: `✓ ${t.imgAddSuccess} (${relPath})` }]);
          }
        }, 250);
        return;
      }

      if (sub === 'remove' || sub === 'rm' || sub === 'delete') {
        const imageArg = getVal('--image');
        if (!imageArg) {
          appendLines([{ tone: 'error', text: 'Error: missing --image </file.iso>.' }]);
          return;
        }
        const normImg = normalizeVentoyPath(imageArg);
        const exists = target.images.some(img => img.relativePath.toLowerCase() === normImg.toLowerCase());
        if (!exists) {
          appendLines([{ tone: 'error', text: `Image '${normImg}' not found on ${getDriveLetter(target, os)}.` }]);
          return;
        }
        const nextImages = target.images.filter(img => img.relativePath.toLowerCase() !== normImg.toLowerCase());
        const nextDefault =
          target.menuConfig.defaultImage?.toLowerCase() === normImg.toLowerCase()
            ? null
            : target.menuConfig.defaultImage;
        onUpdateDriveImagesAndMenu(target.id, nextImages, { ...target.menuConfig, defaultImage: nextDefault });
        appendLines([{ tone: 'success', text: `✓ ${t.imgRemoveSuccess} (${normImg})` }]);
        return;
      }

      appendLines([{ tone: 'error', text: "Use: 'ventoy2026 images <list|add|remove> --drive ...'" }]);
      return;
    }

    // ===== PHASE 2: menu show | order | alias =====
    if (cmd === 'menu') {
      const sub = args[1]?.toLowerCase();
      const driveArg = getVal('--drive') || getVal('-d');
      if (!driveArg) {
        appendLines([{ tone: 'error', text: lang === 'es' ? 'Error: falta --drive <E:|/dev/sdb>.' : 'Error: missing --drive <E:|/dev/sdb>.' }]);
        return;
      }
      const target = findDrive(driveArg, true);
      if (!target) {
        appendLines([{ tone: 'error', text: lang === 'es' ? `No se encontró un pendrive con Ventoy en '${driveArg}'.` : `No Ventoy USB drive found at '${driveArg}'.` }]);
        return;
      }

      if (sub === 'show' || sub === 'view' || sub === 'get') {
        appendLines([{ tone: 'muted', text: buildVentoyJsonPreview(target) }]);
        return;
      }

      if (sub === 'order' || sub === 'set' || sub === 'sort') {
        const orderArg = getVal('--images') || getVal('--order');
        const defaultArg = getVal('--default') || getVal('--default-image');
        const timeoutArg = getVal('--timeout');
        const modeArg = getVal('--mode')?.toLowerCase();

        let nextImages = [...target.images];
        if (orderArg) {
          const requested = orderArg
            .split(/[,;]/)
            .map(s => s.trim())
            .filter(Boolean)
            .map(normalizeVentoyPath);

          const ordered: BootImageItem[] = [];
          for (const path of requested) {
            const found = nextImages.find(i => i.relativePath.toLowerCase() === path.toLowerCase());
            if (found && !ordered.includes(found)) ordered.push(found);
          }
          for (const img of nextImages) {
            if (!ordered.includes(img)) ordered.push(img);
          }
          nextImages = ordered;
        }

        const nextConfig: VentoyMenuConfig = { ...target.menuConfig };
        if (defaultArg) nextConfig.defaultImage = normalizeVentoyPath(defaultArg);
        if (timeoutArg !== undefined) {
          const sec = Number(timeoutArg);
          if (!Number.isInteger(sec) || sec < 0) {
            appendLines([{ tone: 'error', text: `Invalid --timeout '${timeoutArg}'.` }]);
            return;
          }
          nextConfig.timeoutSec = sec;
        }
        if (modeArg) {
          if (modeArg === 'tree' || modeArg === '1') nextConfig.menuMode = 'tree';
          else if (modeArg === 'list' || modeArg === '0') nextConfig.menuMode = 'list';
          else {
            appendLines([{ tone: 'error', text: `Invalid --mode '${modeArg}'. Use 'list' or 'tree'.` }]);
            return;
          }
        }

        onUpdateDriveImagesAndMenu(target.id, nextImages, nextConfig);
        appendLines([{ tone: 'success', text: `✓ ${t.orderSaved}` }]);
        return;
      }

      if (sub === 'alias' || sub === 'rename') {
        const imageArg = getVal('--image');
        const aliasArg = getVal('--alias') ?? '';
        if (!imageArg) {
          appendLines([{ tone: 'error', text: 'Error: missing --image </file.iso>.' }]);
          return;
        }
        const normImg = normalizeVentoyPath(imageArg);
        const found = target.images.some(img => img.relativePath.toLowerCase() === normImg.toLowerCase());
        if (!found) {
          appendLines([{ tone: 'error', text: `Image '${normImg}' not found on ${getDriveLetter(target, os)}.` }]);
          return;
        }
        const nextImages = target.images.map(img =>
          img.relativePath.toLowerCase() === normImg.toLowerCase()
            ? { ...img, alias: aliasArg.trim() || undefined }
            : img
        );
        onUpdateDriveImagesAndMenu(target.id, nextImages, target.menuConfig);
        appendLines([{ tone: 'success', text: `✓ ${t.orderSaved}` }]);
        return;
      }

      appendLines([{ tone: 'error', text: "Use: 'ventoy2026 menu <show|order|alias> --drive ...'" }]);
      return;
    }

    // ===== PHASE 4: unattended list | create | remove =====
    if (cmd === 'unattended' || cmd === 'auto' || cmd === 'auto-install') {
      const sub = args[1]?.toLowerCase();
      const driveArg = getVal('--drive') || getVal('-d');
      if (!driveArg) {
        appendLines([{ tone: 'error', text: lang === 'es' ? 'Error: falta --drive <E:|/dev/sdb>.' : 'Error: missing --drive <E:|/dev/sdb>.' }]);
        return;
      }
      const target = findDrive(driveArg, true);
      if (!target) {
        appendLines([{ tone: 'error', text: lang === 'es' ? `No se encontró un pendrive con Ventoy en '${driveArg}'.` : `No Ventoy USB drive found at '${driveArg}'.` }]);
        return;
      }

      if (sub === 'list' || sub === 'ls') {
        if (hasFlag('--json')) {
          const payload = target.unattended.map(u => ({
            Image: u.imagePath,
            Templates: [u.scriptPath],
            AutoSel: 1,
            Timeout: u.timeoutSec
          }));
          appendLines([{ tone: 'muted', text: JSON.stringify(payload, null, 2) }]);
          return;
        }
        if (target.unattended.length === 0) {
          appendLines([{ tone: 'warn', text: t.unatEmpty }]);
          return;
        }
        appendLines(
          target.unattended.map((u, i) => ({
            text: `  ${i + 1}. ${u.imagePath}  →  ${u.scriptPath} (${u.computerName}, ${u.username}, timeout: ${u.timeoutSec}s)`
          }))
        );
        return;
      }

      if (sub === 'create' || sub === 'add' || sub === 'set') {
        const imageArg = getVal('--image');
        if (!imageArg) {
          appendLines([{ tone: 'error', text: 'Error: missing --image </file.iso>.' }]);
          return;
        }
        const osRaw = (getVal('--os') || 'win11').toLowerCase();
        const osMap: Record<string, UnattendedOsFamily> = {
          win11: 'win11',
          windows11: 'win11',
          win10: 'win10',
          windows10: 'win10',
          ubuntu: 'ubuntu',
          debian: 'debian',
          fedora: 'fedora',
          rhel: 'fedora'
        };
        const osFamily = osMap[osRaw];
        if (!osFamily) {
          appendLines([{ tone: 'error', text: `Invalid --os '${osRaw}'. Use: win11, win10, ubuntu, debian, fedora.` }]);
          return;
        }
        const normImg = normalizeVentoyPath(imageArg);
        const computerName = getVal('--hostname') || getVal('--computer') || 'CROKET-PC';
        const username = getVal('--user') || getVal('--username') || 'croket';
        const password = getVal('--password') || getVal('--pass') || 'ChangeMe2026!';
        const locale = getVal('--locale') || (lang === 'es' ? 'es-ES' : 'en-GB');
        const keyboard = getVal('--keyboard') || getVal('--kb') || (lang === 'es' ? 'es' : 'gb');
        const productKey = getVal('--product-key') || getVal('--key');
        const bypassWin11 = !hasFlag('--no-bypass-win11');
        const enableSsh = !hasFlag('--no-ssh');
        const timeoutSec = Number(getVal('--timeout') ?? 10) || 10;

        const scriptPath = buildUnattendedScriptPath(normImg, osFamily);
        const base = {
          imagePath: normImg,
          osFamily,
          computerName,
          username,
          password,
          locale,
          keyboard,
          productKey,
          bypassWin11,
          enableSsh,
          timeoutSec
        };
        const entry: UnattendedConfig = {
          ...base,
          scriptPath,
          scriptContent: generateUnattendedScript(base)
        };
        const nextList = [
          ...target.unattended.filter(u => u.imagePath.toLowerCase() !== normImg.toLowerCase()),
          entry
        ];
        onUpdateDriveUnattended(target.id, nextList);
        appendLines([
          { tone: 'success', text: `✓ ${t.unatCreated} (${scriptPath} → ${normImg})` }
        ]);
        return;
      }

      if (sub === 'remove' || sub === 'rm' || sub === 'delete') {
        const imageArg = getVal('--image');
        if (!imageArg) {
          appendLines([{ tone: 'error', text: 'Error: missing --image </file.iso>.' }]);
          return;
        }
        const normImg = normalizeVentoyPath(imageArg);
        const exists = target.unattended.some(u => u.imagePath.toLowerCase() === normImg.toLowerCase());
        if (!exists) {
          appendLines([{ tone: 'error', text: `No auto_install binding found for '${normImg}'.` }]);
          return;
        }
        const nextList = target.unattended.filter(u => u.imagePath.toLowerCase() !== normImg.toLowerCase());
        onUpdateDriveUnattended(target.id, nextList);
        appendLines([{ tone: 'success', text: `✓ ${t.unatRemoved} (${normImg})` }]);
        return;
      }

      appendLines([{ tone: 'error', text: "Use: 'ventoy2026 unattended <list|create|remove> --drive ...'" }]);
      return;
    }

    // ===== PHASE 5A: catalog list | download =====
    if (cmd === 'catalog' || cmd === 'isos') {
      const sub = args[1]?.toLowerCase();
      if (sub === 'list' || sub === 'ls') {
        if (hasFlag('--json')) {
          appendLines([{ tone: 'muted', text: JSON.stringify(OFFICIAL_ISO_CATALOG, null, 2) }]);
          return;
        }
        appendLines(
          OFFICIAL_ISO_CATALOG.map(c => ({
            text: `  [${c.category.padEnd(12)}] ${c.id.padEnd(24)} ${c.name} (${formatImageSizeMb(c.sizeMb)})`
          }))
        );
        return;
      }

      if (sub === 'download' || sub === 'dl' || sub === 'install') {
        const driveArg = getVal('--drive') || getVal('-d');
        const idsArg = getVal('--ids');
        if (!driveArg || !idsArg) {
          appendLines([{ tone: 'error', text: 'Usage: ventoy2026 catalog download --drive <USB> --ids <id1,id2> [--position top|bottom]' }]);
          return;
        }
        const target = findDrive(driveArg, true);
        if (!target) {
          appendLines([{ tone: 'error', text: `No Ventoy USB drive found at '${driveArg}'.` }]);
          return;
        }
        const ids = idsArg.split(/[,;]/).map(s => s.trim()).filter(Boolean);
        const entries = ids
          .map(id => OFFICIAL_ISO_CATALOG.find(c => c.id.toLowerCase() === id.toLowerCase()))
          .filter((x): x is NonNullable<typeof x> => Boolean(x));
        if (entries.length === 0) {
          appendLines([{ tone: 'error', text: `No matching catalog IDs in '${idsArg}'. Run 'ventoy2026 catalog list'.` }]);
          return;
        }
        const position = (getVal('--position') || getVal('--pos') || 'bottom').toLowerCase() === 'top' ? 'top' : 'bottom';
        const folder = (getVal('--folder') || 'ISO').replace(/^\/+|\/+$/g, '');

        const steps = [
          { pct: 30, stage: `Downloading ${entries[0].fileName} (SHA-256 streaming)...` },
          { pct: 75, stage: `Verified SHA-256 for ${entries.length} official ISO(s)` },
          { pct: 100, stage: t.stageDone }
        ];
        let idx = 0;
        setRunningPct(steps[0].pct);
        setRunningStage(steps[0].stage);
        const timer = window.setInterval(() => {
          idx += 1;
          if (idx < steps.length) {
            setRunningPct(steps[idx].pct);
            setRunningStage(steps[idx].stage);
          } else {
            window.clearInterval(timer);
            setRunningPct(null);
            setRunningStage('');
            const added: BootImageItem[] = entries.map(e => ({
              relativePath: normalizeVentoyPath(folder ? `${folder}/${e.fileName}` : e.fileName),
              fileName: e.fileName,
              sizeMb: e.sizeMb,
              alias: e.suggestedAlias
            }));
            const addedSet = new Set(added.map(a => a.relativePath.toLowerCase()));
            const kept = target.images.filter(i => !addedSet.has(i.relativePath.toLowerCase()));
            const merged = position === 'top' ? [...added, ...kept] : [...kept, ...added];
            onUpdateDriveImagesAndMenu(target.id, merged, target.menuConfig);
            appendLines([{ tone: 'success', text: `✓ ${entries.length} official ISO(s) downloaded and inserted (${position}) in /ventoy/ventoy.json.` }]);
          }
        }, 260);
        return;
      }

      appendLines([{ tone: 'error', text: "Use: 'ventoy2026 catalog <list|download> ...'" }]);
      return;
    }

    // ===== PHASE 5B: lang list | import =====
    if (cmd === 'lang' || cmd === 'translations') {
      const sub = args[1]?.toLowerCase();
      if (sub === 'list' || sub === 'ls') {
        if (hasFlag('--json')) {
          appendLines([{ tone: 'muted', text: JSON.stringify(BUILTIN_AND_SAMPLE_TRANSLATION_PACKS, null, 2) }]);
          return;
        }
        appendLines(
          BUILTIN_AND_SAMPLE_TRANSLATION_PACKS.map(p => ({
            text: `  ${p.localeCode.padEnd(8)} ${p.displayName.padEnd(24)} (${p.format}) by ${p.author}`
          }))
        );
        return;
      }
      if (sub === 'import' || sub === 'add') {
        const fileArg = getVal('--file') || 'custom.crkwtranslation';
        appendLines([{ tone: 'success', text: `✓ Imported language pack '${fileArg}' into ./translations/ (.json / .crkwtranslation engine).` }]);
        return;
      }
      appendLines([{ tone: 'error', text: "Use: 'ventoy2026 lang <list|import> ...'" }]);
      return;
    }

    // ===== PHASE 7 & 8: repair install [--include-support] =====
    if (cmd === 'repair' || cmd === 'it-repair') {
      const driveArg = getVal('--drive') || getVal('-d');
      if (!driveArg) {
        appendLines([{ tone: 'error', text: 'Usage: ventoy2026 repair install --drive <USB> [--include-support]' }]);
        return;
      }
      const target = findDrive(driveArg, true);
      if (!target) {
        appendLines([{ tone: 'error', text: `No Ventoy USB drive found at '${driveArg}'.` }]);
        return;
      }
      const includeSupport = hasFlag('--include-support');
      const repairPath = '/ISO/CroketWorld-IT-Repair-2026.iso';
      const nextImages: BootImageItem[] = [
        ...target.images.filter(i => i.relativePath.toLowerCase() !== repairPath.toLowerCase()),
        {
          relativePath: repairPath,
          fileName: 'CroketWorld-IT-Repair-2026.iso',
          sizeMb: 780,
          alias: 'CroketWorld IT Repair & Maintenance 2026'
        }
      ];
      onUpdateDriveImagesAndMenu(target.id, nextImages, target.menuConfig);
      appendLines([
        { tone: 'success', text: `✓ Installed Phase 8 default IT Repair ISO (${repairPath}) on ${getDriveLetter(target, os)}.` },
        ...(includeSupport
          ? [{ tone: 'cyan' as const, text: '✓ Installed Phase 7 Boot Support Agent (/ventoy/croket-support.iso) — press F8 in Ventoy menu to report to support.croket.tech.' }]
          : [])
      ]);
      return;
    }

    // ===== PHASE 1: install =====
    if (cmd === 'install') {
      const driveArg = getVal('--drive') || getVal('-d');
      if (!driveArg) {
        appendLines([{ tone: 'error', text: lang === 'es' ? 'Error: falta --drive <E:|/dev/sdb>.' : 'Error: missing --drive <E:|/dev/sdb>.' }]);
        return;
      }

      const target = findDrive(driveArg, false);
      if (!target) {
        appendLines([{ tone: 'error', text: lang === 'es' ? `Pendrive '${driveArg}' no encontrado.` : `USB drive '${driveArg}' not found.` }]);
        return;
      }

      const partArg = (getVal('--partition') || getVal('-p') || 'mbr').toUpperCase();
      const partitionStyle: PartitionStyle = partArg === 'GPT' ? 'GPT' : 'MBR';

      const fsArg = (getVal('--fs') || getVal('-f') || 'exfat').toLowerCase();
      const availFs = getAvailableFileSystems(os);
      const matchedFs = availFs.find(f => f.toLowerCase() === fsArg);
      if (!matchedFs) {
        appendLines([{ tone: 'error', text: `Unsupported filesystem '${fsArg}' on ${os}. Available: ${availFs.join(', ')}` }]);
        return;
      }

      const clusterArg = (getVal('--cluster') || getVal('-c') || 'default').toLowerCase();
      const clusterMatch = CLUSTER_OPTIONS.find(c => c.key === clusterArg);
      if (!clusterMatch) {
        appendLines([{ tone: 'error', text: `Invalid --cluster '${clusterArg}'. Use default, 2kb..512kb, or 1mb..32mb.` }]);
        return;
      }

      const reserveArg = getVal('--reserve') || getVal('-r');
      let reservedSpaceMb = 0;
      if (reserveArg) {
        const parsed = parseReservedSpaceToMb(reserveArg);
        if (parsed === null) {
          appendLines([{ tone: 'error', text: `Invalid --reserve '${reserveArg}'. Example: 1gb or 512mb.` }]);
          return;
        }
        reservedSpaceMb = parsed;
      }

      const alignArg = (getVal('--align4k') || 'true').toLowerCase();
      const align4Kb = alignArg !== 'false' && alignArg !== '0' && alignArg !== 'n';
      const jsonProgress = hasFlag('--json-progress');

      const cfg: InstallConfig = {
        driveId: target.id,
        partitionStyle,
        fileSystem: matchedFs as FileSystemType,
        clusterKey: clusterMatch.key,
        reservedSpaceMb,
        align4Kb
      };

      const nativeCmd = buildNativeBackendCommand(target, cfg, os);
      appendLines([{ tone: 'muted', text: `Backend: ${nativeCmd}` }]);

      const steps = [
        { pct: 20, stage: t.stagePartition },
        { pct: 55, stage: t.stageFormat },
        { pct: 85, stage: t.stageBoot },
        { pct: 100, stage: t.stageDone }
      ];
      let idx = 0;
      setRunningPct(steps[0].pct);
      setRunningStage(steps[0].stage);
      if (jsonProgress) {
        appendLines([{ tone: 'muted', text: JSON.stringify({ Percentage: steps[0].pct, Stage: steps[0].stage }) }]);
      }

      const timer = window.setInterval(() => {
        idx += 1;
        if (idx < steps.length) {
          setRunningPct(steps[idx].pct);
          setRunningStage(steps[idx].stage);
          if (jsonProgress) {
            appendLines([{ tone: 'muted', text: JSON.stringify({ Percentage: steps[idx].pct, Stage: steps[idx].stage }) }]);
          }
        } else {
          window.clearInterval(timer);
          setRunningPct(null);
          setRunningStage('');
          onDriveInstalled(target.id, cfg);
          appendLines([{ tone: 'success', text: `✓ ${t.installSuccess} (${getDriveLetter(target, os)})` }]);
        }
      }, 300);
      return;
    }

    // ===== PHASE 1: update =====
    if (cmd === 'update') {
      const all = hasFlag('--all') || hasFlag('-a');
      const driveArg = getVal('--drive') || getVal('-d');
      const installed = hostDrives.filter(d => d.isVentoyInstalled);

      let targets: SimulatedUsbDrive[] = [];
      if (all) {
        targets = installed;
      } else if (driveArg) {
        const found = findDrive(driveArg, true);
        if (found) targets = [found];
      } else {
        appendLines([{ tone: 'error', text: 'Specify --drive <E:|/dev/sdb> or --all.' }]);
        return;
      }

      if (targets.length === 0) {
        appendLines([{ tone: 'warn', text: t.updateNone }]);
        return;
      }

      appendLines([{ tone: 'muted', text: `Backend: ${targets.map(d => buildNativeUpdateCommand(d, os)).join(' && ')}` }]);

      let pct = 25;
      setRunningPct(pct);
      setRunningStage(t.stageBoot);
      const timer = window.setInterval(() => {
        pct += 25;
        if (pct <= 100) {
          setRunningPct(pct);
          setRunningStage(pct === 100 ? t.stageDone : t.stageSync);
        } else {
          window.clearInterval(timer);
          setRunningPct(null);
          setRunningStage('');
          onDrivesUpdated(targets.map(d => d.id));
          appendLines([
            {
              tone: 'success',
              text: `✓ ${targets.length > 1 ? t.updateAllSuccess : t.updateSuccess} (v${LATEST_VENTOY_VERSION})`
            }
          ]);
        }
      }, 280);
      return;
    }

    appendLines([{ tone: 'error', text: `Unknown command '${args[0]}'. Run 'ventoy2026 --help'.` }]);
  };

  return (
    <div className="flex h-full flex-col overflow-hidden rounded-lg border border-[#243040] bg-[#070B10]">
      <div className="flex flex-wrap items-center justify-between gap-2 border-b border-[#1E2937] bg-[#0E151E] px-4 py-2.5">
        <span className="font-mono text-xs font-semibold text-slate-200">
          {os === 'windows' ? 'PowerShell — ventoy2026.exe' : 'bash — ./ventoy2026'}
        </span>
        <button
          type="button"
          onClick={() => setLines([])}
          className="text-xs text-slate-400 transition-colors hover:text-white"
        >
          {lang === 'es' ? 'Limpiar salida' : 'Clear output'}
        </button>
      </div>

      {/* Quick command bar */}
      <div className="flex flex-wrap gap-1.5 border-b border-[#1E2937] bg-[#0B1117] px-4 py-2.5">
        {quickCommands.map(cmd => (
          <button
            key={cmd}
            type="button"
            onClick={() => runCommand(cmd)}
            disabled={runningPct !== null}
            className="rounded border border-[#243040] bg-[#121A24] px-2.5 py-1 font-mono text-[11px] text-slate-300 transition-colors hover:border-cyan-500/60 hover:text-cyan-300 disabled:opacity-50"
          >
            {cmd.length > 54 ? `${cmd.slice(0, 54)}...` : cmd}
          </button>
        ))}
      </div>

      {/* Output stream */}
      <div className="flex-1 overflow-y-auto p-4 font-mono text-xs leading-relaxed sm:p-5 sm:text-[13px]">
        <div className="space-y-1.5">
          {lines.map(line => {
            const cls =
              line.tone === 'cmd'
                ? 'pt-2 font-semibold text-white'
                : line.tone === 'success'
                  ? 'text-emerald-400'
                  : line.tone === 'warn'
                    ? 'text-amber-300'
                    : line.tone === 'error'
                      ? 'text-rose-400'
                      : line.tone === 'cyan'
                        ? 'font-semibold text-cyan-400'
                        : line.tone === 'muted'
                          ? 'text-slate-400'
                          : 'text-slate-200';
            return (
              <pre key={line.id} className={`whitespace-pre-wrap break-all ${cls}`}>
                {line.text}
              </pre>
            );
          })}

          {runningPct !== null && (
            <div className="py-2 text-cyan-400">
              [{'█'.repeat(Math.round((runningPct / 100) * 30))}
              <span className="text-slate-700">{'░'.repeat(30 - Math.round((runningPct / 100) * 30))}</span>]{' '}
              <span className="font-bold tabular-nums">{runningPct}%</span>{' '}
              <span className="text-slate-400">{runningStage}</span>
            </div>
          )}
          <div ref={endRef} />
        </div>
      </div>

      {/* Shell input */}
      <form
        onSubmit={e => {
          e.preventDefault();
          runCommand(commandInput);
        }}
        className="flex items-center gap-2 border-t border-[#1E2937] bg-[#0B1117] px-4 py-3 font-mono text-xs sm:text-[13px]"
      >
        <span className="shrink-0 text-emerald-400">
          {os === 'windows' ? 'PS>' : '#'}
        </span>
        <input
          type="text"
          value={commandInput}
          onChange={e => setCommandInput(e.target.value)}
          disabled={runningPct !== null}
          placeholder={`ventoy2026 images list --drive ${sampleDriveId}`}
          className="w-full bg-transparent text-white placeholder-slate-600 focus:outline-none"
        />
        <button
          type="submit"
          disabled={runningPct !== null}
          className="shrink-0 rounded bg-cyan-500 px-3 py-1.5 font-sans text-xs font-semibold text-slate-950 transition-colors hover:bg-cyan-400 disabled:opacity-50"
        >
          {lang === 'es' ? 'Ejecutar' : 'Run'}
        </button>
      </form>
    </div>
  );
};
