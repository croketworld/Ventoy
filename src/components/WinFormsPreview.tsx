import React, { useEffect, useRef, useState } from 'react';
import {
  ArrowDown,
  ArrowUp,
  ArrowUpToLine,
  FileCode,
  FolderPlus,
  Pencil,
  RefreshCw,
  Save,
  Star,
  Trash2,
  X
} from 'lucide-react';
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
  UNATTENDED_OS_LABELS,
  buildUnattendedScriptPath,
  buildVentoyJsonPreview,
  extractFileName,
  formatImageSizeMb,
  generateUnattendedScript,
  getAvailableFileSystems,
  getDriveLetter,
  isSupportedImageFile,
  normalizeVentoyPath,
  parseReservedSpaceToMb,
  generateUnattendedPassword
} from '../types/ventoy';
import { LATEST_VENTOY_VERSION, STRINGS } from '../data/localization';
import { CatalogAndTranslationsPanel } from './CatalogAndTranslationsPanel';

type DesktopTab = 'install' | 'update' | 'images' | 'unattended' | 'catalog' | 'help';

interface WinFormsPreviewProps {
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

export const WinFormsPreview: React.FC<WinFormsPreviewProps> = ({
  os,
  lang,
  hostDrives,
  onDriveInstalled,
  onDrivesUpdated,
  onUpdateDriveImagesAndMenu,
  onUpdateDriveUnattended
}) => {
  const isEs = lang === 'es';
  const t = STRINGS[lang];
  const exeName = os === 'windows' ? 'ventoy2026.exe' : './ventoy2026';

  const [tab, setTab] = useState<DesktopTab>('install');
  const [dryRun, setDryRun] = useState(false);

  // Install tab state
  const [installDriveId, setInstallDriveId] = useState<string>(hostDrives[0]?.id ?? '');
  const [partitionStyle, setPartitionStyle] = useState<PartitionStyle>('MBR');
  const [fileSystem, setFileSystem] = useState<FileSystemType>('exFAT');
  const [clusterKey, setClusterKey] = useState<string>('default');
  const [reserveEnabled, setReserveEnabled] = useState(false);
  const [reserveInput, setReserveInput] = useState('1gb');
  const [align4Kb, setAlign4Kb] = useState(true);

  // Double confirmation modal state (0 = closed, 1 = first warning, 2 = second confirmation)
  const [confirmStep, setConfirmStep] = useState<0 | 1 | 2>(0);

  // Update tab state
  const [selectedUpdateId, setSelectedUpdateId] = useState<string>('');

  // Images & Boot Order tab state
  const installedDrives = hostDrives.filter(d => d.isVentoyInstalled);
  const [imagesDriveId, setImagesDriveId] = useState<string>(installedDrives[0]?.id ?? '');
  const [selectedImagePath, setSelectedImagePath] = useState<string | null>(null);
  const [draftImages, setDraftImages] = useState<BootImageItem[]>([]);
  const [draftMenuConfig, setDraftMenuConfig] = useState<VentoyMenuConfig>({
    defaultImage: null,
    timeoutSec: 0,
    menuMode: 'list'
  });
  const [orderDirty, setOrderDirty] = useState(false);

  // In-window dialogs (never browser alert/confirm)
  const [showAddModal, setShowAddModal] = useState(false);
  const [addFilePath, setAddFilePath] = useState(
    os === 'windows' ? SAMPLE_LOCAL_IMAGES[3].winPath : SAMPLE_LOCAL_IMAGES[3].linuxPath
  );
  const [addFolder, setAddFolder] = useState('ISO');
  const [addAlias, setAddAlias] = useState(SAMPLE_LOCAL_IMAGES[3].suggestedAlias);
  const [showJsonModal, setShowJsonModal] = useState(false);
  const [editingAliasTarget, setEditingAliasTarget] = useState<BootImageItem | null>(null);
  const [editingAliasText, setEditingAliasText] = useState('');
  const [removeTarget, setRemoveTarget] = useState<BootImageItem | null>(null);

  // Phase 4: Unattended Installations tab state
  const [unatDriveId, setUnatDriveId] = useState<string>(installedDrives[0]?.id ?? '');
  const [unatIso, setUnatIso] = useState<string>(installedDrives[0]?.images[0]?.relativePath ?? '');
  const [unatOs, setUnatOs] = useState<UnattendedOsFamily>('win11');
  const [unatHost, setUnatHost] = useState('CROKET-PC');
  const [unatUser, setUnatUser] = useState('croket');
  const [unatPass, setUnatPass] = useState('');
  const [unatLocale, setUnatLocale] = useState(isEs ? 'es-ES' : 'en-GB');
  const [unatKb, setUnatKb] = useState(isEs ? 'es' : 'gb');
  const [unatKey, setUnatKey] = useState('');
  const [unatBypassWin11, setUnatBypassWin11] = useState(true);
  const [unatEnableSsh, setUnatEnableSsh] = useState(true);
  const [previewScriptModal, setPreviewScriptModal] = useState<{ title: string; content: string } | null>(null);

  // Progress & CLI bridge bar
  const [busy, setBusy] = useState(false);
  const [progressPct, setProgressPct] = useState(0);
  const [progressError, setProgressError] = useState(false);
  const [stageText, setStageText] = useState(
    isEs
      ? 'Listo. Todas las acciones invocan ventoy2026.exe mediante argumentos CLI.'
      : 'Ready. All actions invoke ventoy2026.exe via CLI arguments.'
  );
  const [lastCliCmd, setLastCliCmd] = useState(`${exeName} list --json --lang ${lang}`);
  const timerRef = useRef<number | null>(null);

  useEffect(() => {
    return () => {
      if (timerRef.current) window.clearInterval(timerRef.current);
    };
  }, []);

  // Keep selected drive IDs valid when hostDrives changes
  useEffect(() => {
    if (!hostDrives.some(d => d.id === installDriveId)) {
      setInstallDriveId(hostDrives[0]?.id ?? '');
    }
    const inst = hostDrives.filter(d => d.isVentoyInstalled);
    if (!inst.some(d => d.id === selectedUpdateId)) {
      setSelectedUpdateId(inst[0]?.id ?? '');
    }
    if (!inst.some(d => d.id === imagesDriveId)) {
      setImagesDriveId(inst[0]?.id ?? '');
    }
    if (!inst.some(d => d.id === unatDriveId)) {
      setUnatDriveId(inst[0]?.id ?? '');
    }
  }, [hostDrives, installDriveId, selectedUpdateId, imagesDriveId, unatDriveId]);

  const activeImagesDrive = installedDrives.find(d => d.id === imagesDriveId) ?? null;
  const activeUnatDrive = installedDrives.find(d => d.id === unatDriveId) ?? null;

  useEffect(() => {
    if (activeUnatDrive) {
      if (!activeUnatDrive.images.some(i => i.relativePath === unatIso)) {
        setUnatIso(activeUnatDrive.images[0]?.relativePath ?? '');
      }
    } else {
      setUnatIso('');
    }
  }, [unatDriveId, activeUnatDrive?.images.length, unatIso, activeUnatDrive]);

  useEffect(() => {
    if (activeImagesDrive) {
      setDraftImages(activeImagesDrive.images.map(i => ({ ...i })));
      setDraftMenuConfig({ ...activeImagesDrive.menuConfig });
      setOrderDirty(false);
      setSelectedImagePath(activeImagesDrive.images[0]?.relativePath ?? null);
    } else {
      setDraftImages([]);
      setSelectedImagePath(null);
    }
  }, [imagesDriveId, activeImagesDrive?.images.length, activeImagesDrive?.ventoyVersion]);

  const availableFs = getAvailableFileSystems(os);
  useEffect(() => {
    if (!availableFs.includes(fileSystem)) {
      setFileSystem('exFAT');
    }
  }, [os, availableFs, fileSystem]);

  const selectedInstallDrive = hostDrives.find(d => d.id === installDriveId) ?? null;

  const buildInstallCliPreview = (): string => {
    const letter = selectedInstallDrive ? getDriveLetter(selectedInstallDrive, os) : os === 'windows' ? 'E:' : '/dev/sdb';
    const parts = [
      exeName,
      'install',
      '--drive', letter,
      '--partition', partitionStyle.toLowerCase(),
      '--fs', fileSystem.toLowerCase(),
      '--cluster', clusterKey,
      '--align4k', align4Kb ? 'true' : 'false'
    ];
    if (reserveEnabled && reserveInput.trim()) {
      parts.push('--reserve', reserveInput.trim());
    }
    parts.push('--lang', lang, '--yes', '--json-progress');
    if (dryRun) parts.push('--dry-run');
    return parts.join(' ');
  };

  const runProgressTask = (
    cmd: string,
    stages: { pct: number; text: string }[],
    onFinish: () => void
  ) => {
    if (timerRef.current) window.clearInterval(timerRef.current);
    setBusy(true);
    setProgressError(false);
    setLastCliCmd(cmd);
    setProgressPct(stages[0].pct);
    setStageText(stages[0].text);

    let idx = 0;
    timerRef.current = window.setInterval(() => {
      idx += 1;
      if (idx < stages.length) {
        setProgressPct(stages[idx].pct);
        setStageText(stages[idx].text);
      } else {
        if (timerRef.current) {
          window.clearInterval(timerRef.current);
          timerRef.current = null;
        }
        onFinish();
        setBusy(false);
      }
    }, 260);
  };

  const handleGlobalRefresh = () => {
    const cmd = `${exeName} list --json --lang ${lang}`;
    setLastCliCmd(cmd);
    setProgressError(false);
    setProgressPct(100);
    setStageText(
      isEs
        ? `Escaneo completado vía CLI: ${hostDrives.length} pendrives detectados (${installedDrives.length} con Ventoy).`
        : `CLI scan complete: ${hostDrives.length} USB drives detected (${installedDrives.length} with Ventoy).`
    );
  };

  const handleBeginInstall = () => {
    if (!selectedInstallDrive) {
      setProgressError(true);
      setStageText(t.noDrivesFound);
      return;
    }
    if (reserveEnabled && parseReservedSpaceToMb(reserveInput) === null) {
      setProgressError(true);
      setStageText(t.reserveInvalid);
      return;
    }
    setConfirmStep(1);
  };

  const handleConfirmedInstall = () => {
    setConfirmStep(0);
    if (!selectedInstallDrive) return;

    const reservedMb = reserveEnabled ? (parseReservedSpaceToMb(reserveInput) ?? 0) : 0;
    const cmd = buildInstallCliPreview();
    const cfg: InstallConfig = {
      driveId: selectedInstallDrive.id,
      partitionStyle,
      fileSystem,
      clusterKey,
      reservedSpaceMb: reservedMb,
      align4Kb
    };

    runProgressTask(
      cmd,
      [
        { pct: 12, text: t.stageInit },
        { pct: 34, text: `${t.stagePartition} (${partitionStyle})` },
        { pct: 62, text: `${t.stageFormat} (${fileSystem})` },
        { pct: 86, text: t.stageBoot },
        { pct: 100, text: dryRun ? `[DRY-RUN] ${t.installSuccess}` : `${t.installSuccess} (${getDriveLetter(selectedInstallDrive, os)})` }
      ],
      () => {
        if (!dryRun) {
          onDriveInstalled(selectedInstallDrive.id, cfg);
        }
      }
    );
  };

  const handleUpdate = (updateAll: boolean) => {
    const targets = updateAll
      ? installedDrives
      : installedDrives.filter(d => d.id === selectedUpdateId);
    if (targets.length === 0) return;

    const cmd = updateAll
      ? `${exeName} update --all --lang ${lang} --yes --json-progress${dryRun ? ' --dry-run' : ''}`
      : `${exeName} update --drive ${getDriveLetter(targets[0], os)} --lang ${lang} --yes --json-progress${dryRun ? ' --dry-run' : ''}`;

    runProgressTask(
      cmd,
      [
        { pct: 18, text: t.stageInit },
        { pct: 52, text: t.stageBoot },
        { pct: 86, text: t.stageSync },
        {
          pct: 100,
          text: `${dryRun ? '[DRY-RUN] ' : ''}${updateAll ? t.updateAllSuccess : t.updateSuccess} (v${LATEST_VENTOY_VERSION})`
        }
      ],
      () => {
        if (!dryRun) {
          onDrivesUpdated(targets.map(d => d.id));
        }
      }
    );
  };

  const handleConfirmAddImage = () => {
    if (!activeImagesDrive) return;
    if (!isSupportedImageFile(addFilePath)) {
      setProgressError(true);
      setStageText(t.imgUnsupportedExt);
      return;
    }

    const fileName = extractFileName(addFilePath);
    const cleanFolder = addFolder.trim().replace(/\\/g, '/').replace(/^\/+|\/+$/g, '');
    const relPath = cleanFolder ? normalizeVentoyPath(`${cleanFolder}/${fileName}`) : normalizeVentoyPath(fileName);

    if (activeImagesDrive.images.some(img => img.relativePath.toLowerCase() === relPath.toLowerCase())) {
      setProgressError(true);
      setStageText(t.imgAlreadyExists);
      return;
    }

    const sample = SAMPLE_LOCAL_IMAGES.find(s => s.fileName.toLowerCase() === fileName.toLowerCase());
    const sizeMb = sample?.sizeMb ?? 2340;
    const driveLabel = getDriveLetter(activeImagesDrive, os);
    const cmd = `${exeName} images add --drive ${driveLabel} --file "${addFilePath}"${cleanFolder ? ` --folder ${cleanFolder}` : ''}${addAlias.trim() ? ` --alias "${addAlias.trim()}"` : ''} --json-progress${dryRun ? ' --dry-run' : ''}`;

    setShowAddModal(false);
    runProgressTask(
      cmd,
      [
        { pct: 20, text: `${t.imgAddStageCopy}: ${fileName} (146.4 MB/s)` },
        { pct: 54, text: `${t.imgAddStageCopy}: ${fileName} (161.2 MB/s)` },
        { pct: 88, text: t.imgAddStageJson },
        { pct: 100, text: `${dryRun ? '[DRY-RUN] ' : ''}${t.imgAddSuccess} (${relPath})` }
      ],
      () => {
        if (!dryRun) {
          const nextImages: BootImageItem[] = [
            ...activeImagesDrive.images,
            { relativePath: relPath, fileName, sizeMb, alias: addAlias.trim() || undefined }
          ];
          onUpdateDriveImagesAndMenu(activeImagesDrive.id, nextImages, activeImagesDrive.menuConfig);
          setDraftImages(nextImages);
          setSelectedImagePath(relPath);
        }
      }
    );
  };

  const selectedImgIdx = draftImages.findIndex(i => i.relativePath === selectedImagePath);

  const moveDraft = (dir: 'up' | 'down' | 'top') => {
    if (selectedImgIdx < 0) return;
    const next = [...draftImages];
    if (dir === 'up' && selectedImgIdx > 0) {
      [next[selectedImgIdx - 1], next[selectedImgIdx]] = [next[selectedImgIdx], next[selectedImgIdx - 1]];
    } else if (dir === 'down' && selectedImgIdx < next.length - 1) {
      [next[selectedImgIdx + 1], next[selectedImgIdx]] = [next[selectedImgIdx], next[selectedImgIdx + 1]];
    } else if (dir === 'top' && selectedImgIdx > 0) {
      const [item] = next.splice(selectedImgIdx, 1);
      next.unshift(item);
    } else {
      return;
    }
    setDraftImages(next);
    setOrderDirty(true);
  };

  const markDraftDefault = () => {
    if (selectedImgIdx < 0) return;
    setDraftMenuConfig(prev => ({ ...prev, defaultImage: draftImages[selectedImgIdx].relativePath }));
    setOrderDirty(true);
  };

  const handleSaveOrder = () => {
    if (!activeImagesDrive) return;
    const driveLabel = getDriveLetter(activeImagesDrive, os);
    const orderedCsv = draftImages.map(i => i.relativePath).join(',');
    const cmd = `${exeName} menu order --drive ${driveLabel} --images "${orderedCsv}"${draftMenuConfig.defaultImage ? ` --default "${draftMenuConfig.defaultImage}"` : ''} --timeout ${draftMenuConfig.timeoutSec} --mode ${draftMenuConfig.menuMode} --json${dryRun ? ' --dry-run' : ''}`;

    setLastCliCmd(cmd);
    if (!dryRun) {
      onUpdateDriveImagesAndMenu(activeImagesDrive.id, draftImages, draftMenuConfig);
    }
    setOrderDirty(false);
    setProgressError(false);
    setProgressPct(100);
    setStageText(`${dryRun ? '[DRY-RUN] ' : ''}${t.orderSaved}`);
  };

  const handleSaveAlias = () => {
    if (!activeImagesDrive || !editingAliasTarget) return;
    const driveLabel = getDriveLetter(activeImagesDrive, os);
    const cmd = `${exeName} menu alias --drive ${driveLabel} --image ${editingAliasTarget.relativePath} --alias "${editingAliasText.trim()}" --json${dryRun ? ' --dry-run' : ''}`;
    setLastCliCmd(cmd);

    const nextDraft = draftImages.map(img =>
      img.relativePath === editingAliasTarget.relativePath
        ? { ...img, alias: editingAliasText.trim() || undefined }
        : img
    );
    setDraftImages(nextDraft);
    if (!dryRun) {
      onUpdateDriveImagesAndMenu(activeImagesDrive.id, nextDraft, draftMenuConfig);
    }
    setEditingAliasTarget(null);
    setProgressError(false);
    setProgressPct(100);
    setStageText(`${dryRun ? '[DRY-RUN] ' : ''}${t.orderSaved}`);
  };

  const handleConfirmRemove = () => {
    if (!activeImagesDrive || !removeTarget) return;
    const driveLabel = getDriveLetter(activeImagesDrive, os);
    const cmd = `${exeName} images remove --drive ${driveLabel} --image ${removeTarget.relativePath} --yes --json${dryRun ? ' --dry-run' : ''}`;
    setLastCliCmd(cmd);

    if (!dryRun) {
      const nextImages = draftImages.filter(i => i.relativePath !== removeTarget.relativePath);
      const nextDefault =
        draftMenuConfig.defaultImage === removeTarget.relativePath ? null : draftMenuConfig.defaultImage;
      const nextCfg = { ...draftMenuConfig, defaultImage: nextDefault };
      onUpdateDriveImagesAndMenu(activeImagesDrive.id, nextImages, nextCfg);
      setDraftImages(nextImages);
      setDraftMenuConfig(nextCfg);
      setSelectedImagePath(nextImages[0]?.relativePath ?? null);
    }
    setRemoveTarget(null);
    setProgressError(false);
    setProgressPct(100);
    setStageText(`${dryRun ? '[DRY-RUN] ' : ''}${t.imgRemoveSuccess}`);
  };

  const buildUnattendedCliPreview = (): string => {
    const driveLabel = activeUnatDrive ? getDriveLetter(activeUnatDrive, os) : os === 'windows' ? 'E:' : '/dev/sdb';
    const parts = [
      exeName,
      'unattended', 'create',
      '--drive', driveLabel,
      '--image', unatIso || '/Windows11.iso',
      '--os', unatOs,
      '--hostname', unatHost.trim() || 'CROKET-PC',
      '--user', unatUser.trim() || 'croket',
      '--locale', unatLocale.trim() || 'es-ES',
      '--keyboard', unatKb.trim() || 'es'
    ];
    if (unatKey.trim()) parts.push('--product-key', unatKey.trim());
    if (unatOs === 'win11' && !unatBypassWin11) parts.push('--no-bypass-win11');
    if (unatOs !== 'win11' && unatOs !== 'win10' && !unatEnableSsh) parts.push('--no-ssh');
    parts.push('--json', '--lang', lang);
    if (dryRun) parts.push('--dry-run');
    return parts.join(' ');
  };

  const buildUnattendedDraftConfig = (): UnattendedConfig => {
    const iso = unatIso || '/Windows11.iso';
    const scriptPath = buildUnattendedScriptPath(iso, unatOs);
    const base = {
      imagePath: iso,
      osFamily: unatOs,
      computerName: unatHost.trim() || 'CROKET-PC',
      username: unatUser.trim() || 'croket',
      password: unatPass || generateUnattendedPassword(),
      locale: unatLocale.trim() || 'es-ES',
      keyboard: unatKb.trim() || 'es',
      productKey: unatKey.trim() || undefined,
      bypassWin11: unatBypassWin11,
      enableSsh: unatEnableSsh,
      timeoutSec: 10
    };
    return {
      ...base,
      scriptPath,
      scriptContent: generateUnattendedScript(base)
    };
  };

  const handleCreateUnattended = () => {
    if (!activeUnatDrive || !unatIso) {
      setProgressError(true);
      setStageText(isEs ? 'Selecciona un pendrive Ventoy y una imagen ISO.' : 'Select a Ventoy USB drive and an ISO image.');
      return;
    }
    const entry = buildUnattendedDraftConfig();
    const cmd = buildUnattendedCliPreview();
    setLastCliCmd(cmd);
    if (!dryRun) {
      const nextList = [
        ...activeUnatDrive.unattended.filter(u => u.imagePath.toLowerCase() !== entry.imagePath.toLowerCase()),
        entry
      ];
      onUpdateDriveUnattended(activeUnatDrive.id, nextList);
    }
    setProgressError(false);
    setProgressPct(100);
    setStageText(`${dryRun ? '[DRY-RUN] ' : ''}${t.unatCreated} (${entry.scriptPath})${unatPass || dryRun ? '' : `. ${t.unatGeneratedPass} ${entry.password}`}`);
  };

  const handleRemoveUnattended = (imagePath: string) => {
    if (!activeUnatDrive) return;
    const driveLabel = getDriveLetter(activeUnatDrive, os);
    const cmd = `${exeName} unattended remove --drive ${driveLabel} --image ${imagePath} --yes --json --lang ${lang}${dryRun ? ' --dry-run' : ''}`;
    setLastCliCmd(cmd);
    if (!dryRun) {
      const nextList = activeUnatDrive.unattended.filter(u => u.imagePath !== imagePath);
      onUpdateDriveUnattended(activeUnatDrive.id, nextList);
    }
    setProgressError(false);
    setProgressPct(100);
    setStageText(`${dryRun ? '[DRY-RUN] ' : ''}${t.unatRemoved}`);
  };

  const previewDriveForJson: SimulatedUsbDrive | null = activeImagesDrive
    ? { ...activeImagesDrive, images: draftImages, menuConfig: draftMenuConfig }
    : null;

  const barFillClass = progressError
    ? 'bg-rose-500'
    : progressPct >= 100
      ? 'bg-emerald-500'
      : progressPct >= 60
        ? 'bg-cyan-400'
        : 'bg-sky-400';

  return (
    <div className="relative flex h-full flex-col overflow-hidden rounded-lg border border-[#243040] bg-[#0B1117]">
      {/* Native-style WinForms Titlebar & Header */}
      <div className="flex flex-wrap items-center justify-between gap-3 border-b border-[#1E2937] bg-[#0E151E] px-4 py-3">
        <div className="flex items-center gap-3">
          <img
            src="/assets/aistudio/Logo_44c49070.png"
            alt="Ventoy 2026 Desktop"
            referrerPolicy="no-referrer"
            className="h-8 w-8 rounded-full object-cover"
          />
          <div>
            <div className="text-sm font-bold leading-tight text-white">
              Ventoy 2026 by CroketWorld
            </div>
            <div className="flex items-center gap-2 text-xs text-slate-400">
              <a
                href="https://croket.tech"
                target="_blank"
                rel="noreferrer"
                className="text-cyan-400 hover:underline"
              >
                https://croket.tech
              </a>
              <span>·</span>
              <span className="font-mono text-[11px]">Ventoy2026.Desktop (WinForms .NET 11)</span>
            </div>
          </div>
        </div>

        <div className="flex items-center gap-3">
          <label className="flex cursor-pointer items-center gap-1.5 text-xs text-slate-300">
            <input
              type="checkbox"
              checked={dryRun}
              onChange={e => setDryRun(e.target.checked)}
              className="accent-cyan-400"
            />
            <span>Dry-Run</span>
          </label>
          <button
            type="button"
            disabled={busy}
            onClick={handleGlobalRefresh}
            className="flex items-center gap-1.5 rounded border border-[#243040] bg-[#131C27] px-3 py-1.5 text-xs font-medium text-slate-200 transition-colors hover:border-cyan-500/60 hover:text-white disabled:opacity-50"
          >
            <RefreshCw className="h-3.5 w-3.5" />
            <span>{isEs ? 'Refrescar USB' : 'Refresh USB'}</span>
          </button>
        </div>
      </div>

      {/* WinForms Tab Bar */}
      <div className="flex gap-1 border-b border-[#1E2937] bg-[#0D141C] px-4 pt-2 text-xs font-medium">
        {(
          [
            ['install', isEs ? '1. Instalar' : '1. Install'],
            ['update', isEs ? '2. Actualizar' : '2. Update'],
            ['images', isEs ? '3. Imágenes y Menú' : '3. Images & Boot Order'],
            ['unattended', isEs ? '4. Desatendida' : '4. Unattended'],
            ['catalog', isEs ? '5. Catálogo & Idiomas' : '5. Catalog & Langs'],
            ['help', isEs ? '6. Ayuda / CLI' : '6. Help / CLI']
          ] as [DesktopTab, string][]
        ).map(([key, label]) => (
          <button
            key={key}
            type="button"
            disabled={busy}
            onClick={() => setTab(key)}
            className={`rounded-t border-x border-t px-4 py-2 transition-colors ${
              tab === key
                ? 'border-[#243040] bg-[#0B1117] text-cyan-300'
                : 'border-transparent text-slate-400 hover:text-slate-100'
            }`}
          >
            {label}
          </button>
        ))}
      </div>

      {/* Tab Content Area */}
      <div className="min-h-0 flex-1 overflow-y-auto p-5 sm:p-6">
        {/* TAB 1: INSTALL */}
        {tab === 'install' && (
          <div className="max-w-2xl space-y-4">
            <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
              <div className="sm:col-span-2">
                <label className="mb-1.5 block text-xs text-slate-400">{t.sumDrive}</label>
                <select
                  value={installDriveId}
                  onChange={e => setInstallDriveId(e.target.value)}
                  disabled={busy}
                  className="w-full rounded border border-[#243040] bg-[#131C27] px-3 py-2 text-sm text-white focus:border-cyan-400 focus:outline-none"
                >
                  {hostDrives.length === 0 ? (
                    <option value="">{t.noDrivesFound}</option>
                  ) : (
                    hostDrives.map(d => (
                      <option key={d.id} value={d.id}>
                        {getDriveLetter(d, os)} - {d.name} ({d.sizeGb} GB)
                        {d.isVentoyInstalled ? ` (${t.installedTag} v${d.ventoyVersion ?? LATEST_VENTOY_VERSION})` : ''}
                      </option>
                    ))
                  )}
                </select>
              </div>

              <div>
                <label className="mb-1.5 block text-xs text-slate-400">{t.sumPartition}</label>
                <select
                  value={partitionStyle}
                  onChange={e => setPartitionStyle(e.target.value as PartitionStyle)}
                  disabled={busy}
                  className="w-full rounded border border-[#243040] bg-[#131C27] px-3 py-2 text-sm text-white focus:border-cyan-400 focus:outline-none"
                >
                  <option value="MBR">MBR ({t.defaultTag})</option>
                  <option value="GPT">GPT</option>
                </select>
              </div>

              <div>
                <label className="mb-1.5 block text-xs text-slate-400">{t.sumFs}</label>
                <select
                  value={fileSystem}
                  onChange={e => setFileSystem(e.target.value as FileSystemType)}
                  disabled={busy}
                  className="w-full rounded border border-[#243040] bg-[#131C27] px-3 py-2 text-sm text-white focus:border-cyan-400 focus:outline-none"
                >
                  {availableFs.map(fs => (
                    <option key={fs} value={fs}>
                      {fs}{fs === 'exFAT' ? ` (${t.defaultTag})` : ''}
                    </option>
                  ))}
                </select>
              </div>

              <div>
                <label className="mb-1.5 block text-xs text-slate-400">{t.sumCluster}</label>
                <select
                  value={clusterKey}
                  onChange={e => setClusterKey(e.target.value)}
                  disabled={busy}
                  className="w-full rounded border border-[#243040] bg-[#131C27] px-3 py-2 text-sm text-white focus:border-cyan-400 focus:outline-none"
                >
                  {CLUSTER_OPTIONS.map(c => (
                    <option key={c.key} value={c.key}>
                      {isEs ? c.labelEs : c.labelEn}
                    </option>
                  ))}
                </select>
              </div>

              <div>
                <label className="mb-1.5 block text-xs text-slate-400">{t.sumReserve}</label>
                <div className="flex items-center gap-2">
                  <input
                    type="checkbox"
                    checked={reserveEnabled}
                    onChange={e => setReserveEnabled(e.target.checked)}
                    disabled={busy}
                    className="h-4 w-4 accent-cyan-400"
                  />
                  <input
                    type="text"
                    value={reserveInput}
                    onChange={e => setReserveInput(e.target.value)}
                    disabled={busy || !reserveEnabled}
                    placeholder="1gb / 512mb"
                    className="w-full rounded border border-[#243040] bg-[#131C27] px-3 py-1.5 font-mono text-sm text-white placeholder-slate-500 focus:border-cyan-400 focus:outline-none disabled:opacity-40"
                  />
                </div>
              </div>
            </div>

            <label className="flex cursor-pointer items-center gap-2 pt-1 text-xs text-slate-200">
              <input
                type="checkbox"
                checked={align4Kb}
                onChange={e => setAlign4Kb(e.target.checked)}
                disabled={busy}
                className="h-4 w-4 accent-cyan-400"
              />
              <span>{t.sumAlign}</span>
            </label>

            {/* Transparent CLI invocation preview */}
            <div className="rounded border border-[#1E2937] bg-[#070B10] px-3.5 py-2.5">
              <div className="mb-1 text-[11px] text-slate-500">
                {isEs ? 'Comando CLI que invocará WinForms:' : 'CLI command invoked by WinForms:'}
              </div>
              <div className="break-all font-mono text-xs text-cyan-300">{buildInstallCliPreview()}</div>
            </div>

            <div className="pt-1">
              <button
                type="button"
                disabled={busy || !selectedInstallDrive}
                onClick={handleBeginInstall}
                className="rounded-md bg-cyan-500 px-5 py-2.5 text-sm font-semibold text-slate-950 transition-colors hover:bg-cyan-400 disabled:opacity-40"
              >
                {isEs ? 'Instalar Ventoy' : 'Install Ventoy'}
              </button>
            </div>
          </div>
        )}

        {/* TAB 2: UPDATE */}
        {tab === 'update' && (
          <div className="space-y-4">
            <div className="text-xs text-slate-400">{t.updateHint}</div>

            {installedDrives.length === 0 ? (
              <div className="rounded border border-[#1E2937] bg-[#0E151E] p-6 text-sm text-amber-300">
                {t.updateNone}
              </div>
            ) : (
              <div className="overflow-hidden rounded border border-[#1E2937] bg-[#0E151E]">
                <table className="w-full text-left text-xs">
                  <thead className="border-b border-[#1E2937] bg-[#121A24] text-slate-400">
                    <tr>
                      <th className="px-4 py-2.5 font-medium">{isEs ? 'Unidad' : 'Drive'}</th>
                      <th className="px-4 py-2.5 font-medium">{isEs ? 'Dispositivo' : 'Device'}</th>
                      <th className="px-4 py-2.5 font-medium">{isEs ? 'Capacidad' : 'Capacity'}</th>
                      <th className="px-4 py-2.5 font-medium">Ventoy</th>
                      <th className="px-4 py-2.5 font-medium">ISOs</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-[#1E2937]">
                    {installedDrives.map(d => {
                      const active = d.id === selectedUpdateId;
                      return (
                        <tr
                          key={d.id}
                          onClick={() => setSelectedUpdateId(d.id)}
                          className={`cursor-pointer transition-colors ${
                            active ? 'bg-cyan-500/15 text-white' : 'text-slate-300 hover:bg-white/5'
                          }`}
                        >
                          <td className="px-4 py-2.5 font-mono font-semibold text-cyan-300">
                            {getDriveLetter(d, os)}
                          </td>
                          <td className="px-4 py-2.5">{d.name}</td>
                          <td className="px-4 py-2.5 font-mono tabular-nums">{d.sizeGb} GB</td>
                          <td className="px-4 py-2.5 font-mono text-emerald-400">
                            v{d.ventoyVersion ?? LATEST_VENTOY_VERSION}
                          </td>
                          <td className="px-4 py-2.5 font-mono tabular-nums text-slate-400">
                            {d.images.length}
                          </td>
                        </tr>
                      );
                    })}
                  </tbody>
                </table>
              </div>
            )}

            <div className="flex flex-wrap items-center gap-3">
              <button
                type="button"
                disabled={busy || !selectedUpdateId}
                onClick={() => handleUpdate(false)}
                className="rounded-md bg-cyan-500 px-4 py-2 text-xs font-semibold text-slate-950 transition-colors hover:bg-cyan-400 disabled:opacity-40"
              >
                {isEs ? 'Actualizar seleccionado' : 'Update selected'}
              </button>

              {installedDrives.length > 1 && (
                <button
                  type="button"
                  disabled={busy}
                  onClick={() => handleUpdate(true)}
                  className="rounded-md border border-emerald-500/50 bg-emerald-950/30 px-4 py-2 text-xs font-semibold text-emerald-300 transition-colors hover:border-emerald-400 hover:text-white disabled:opacity-40"
                >
                  {t.updateAll} ({installedDrives.length})
                </button>
              )}
            </div>
          </div>
        )}

        {/* TAB 3: IMAGES & BOOT ORDER */}
        {tab === 'images' && (
          <div className="space-y-4">
            <div className="flex flex-wrap items-center justify-between gap-3">
              <select
                value={imagesDriveId}
                onChange={e => setImagesDriveId(e.target.value)}
                disabled={busy || installedDrives.length === 0}
                className="min-w-64 flex-1 rounded border border-[#243040] bg-[#131C27] px-3 py-2 text-xs text-white focus:border-cyan-400 focus:outline-none sm:max-w-md"
              >
                {installedDrives.length === 0 ? (
                  <option value="">{t.updateNone}</option>
                ) : (
                  installedDrives.map(d => (
                    <option key={d.id} value={d.id}>
                      {getDriveLetter(d, os)} - {d.name} ({d.images.length} ISOs)
                    </option>
                  ))
                )}
              </select>

              <div className="flex flex-wrap items-center gap-2">
                <button
                  type="button"
                  disabled={busy || !activeImagesDrive}
                  onClick={() => setShowAddModal(true)}
                  className="flex items-center gap-1.5 rounded bg-cyan-500 px-3.5 py-2 text-xs font-semibold text-slate-950 transition-colors hover:bg-cyan-400 disabled:opacity-40"
                >
                  <FolderPlus className="h-3.5 w-3.5" />
                  <span>{isEs ? 'Añadir imagen' : 'Add image'}</span>
                </button>
                <button
                  type="button"
                  disabled={busy || !activeImagesDrive}
                  onClick={() => {
                    if (activeImagesDrive) {
                      setLastCliCmd(`${exeName} menu show --drive ${getDriveLetter(activeImagesDrive, os)} --json`);
                    }
                    setShowJsonModal(true);
                  }}
                  className="flex items-center gap-1.5 rounded border border-[#243040] bg-[#131C27] px-3 py-2 text-xs font-medium text-slate-200 transition-colors hover:border-cyan-500/60 hover:text-white disabled:opacity-40"
                >
                  <FileCode className="h-3.5 w-3.5" />
                  <span>ventoy.json</span>
                </button>
              </div>
            </div>

            {activeImagesDrive ? (
              <>
                <div className="flex flex-col gap-4 xl:flex-row">
                  <div className="min-w-0 flex-1 overflow-x-auto rounded border border-[#1E2937] bg-[#0E151E]">
                    {draftImages.length === 0 ? (
                      <div className="p-6 text-xs text-amber-300">{t.imgListEmpty}</div>
                    ) : (
                      <table className="w-full text-left text-xs">
                        <thead className="border-b border-[#1E2937] bg-[#121A24] text-slate-400">
                          <tr>
                            <th className="px-3 py-2.5 font-medium">#</th>
                            <th className="px-3 py-2.5 font-medium">{isEs ? 'Ruta' : 'Path'}</th>
                            <th className="px-3 py-2.5 font-medium">Alias</th>
                            <th className="px-3 py-2.5 font-medium">{isEs ? 'Tamaño' : 'Size'}</th>
                            <th className="px-3 py-2.5 font-medium">{isEs ? 'Arranque' : 'Boot'}</th>
                          </tr>
                        </thead>
                        <tbody className="divide-y divide-[#1E2937]">
                          {draftImages.map((img, i) => {
                            const selected = img.relativePath === selectedImagePath;
                            const isDef = draftMenuConfig.defaultImage === img.relativePath;
                            return (
                              <tr
                                key={img.relativePath}
                                onClick={() => setSelectedImagePath(img.relativePath)}
                                className={`cursor-pointer transition-colors ${
                                  selected ? 'bg-cyan-500/15 text-white' : 'text-slate-300 hover:bg-white/5'
                                }`}
                              >
                                <td className="px-3 py-2.5 font-mono font-bold tabular-nums text-cyan-400">
                                  #{i + 1}
                                </td>
                                <td className="px-3 py-2.5 font-mono">{img.relativePath}</td>
                                <td className="px-3 py-2.5">{img.alias ?? '—'}</td>
                                <td className="px-3 py-2.5 font-mono tabular-nums text-slate-400">
                                  {formatImageSizeMb(img.sizeMb)}
                                </td>
                                <td className="px-3 py-2.5 font-mono text-emerald-400">
                                  {isDef ? `★ ${t.imgDefaultBadge}` : ''}
                                </td>
                              </tr>
                            );
                          })}
                        </tbody>
                      </table>
                    )}
                  </div>

                  {/* Side action buttons matching WinForms MainForm */}
                  <div className="flex shrink-0 flex-wrap gap-2 xl:w-36 xl:flex-col">
                    <button
                      type="button"
                      disabled={busy || selectedImgIdx <= 0}
                      onClick={() => moveDraft('up')}
                      className="flex items-center justify-center gap-1.5 rounded border border-[#243040] bg-[#131C27] px-3 py-2 text-xs text-slate-200 hover:border-cyan-400 hover:text-white disabled:opacity-35"
                    >
                      <ArrowUp className="h-3.5 w-3.5" />
                      <span>{isEs ? 'Subir' : 'Move up'}</span>
                    </button>
                    <button
                      type="button"
                      disabled={busy || selectedImgIdx < 0 || selectedImgIdx >= draftImages.length - 1}
                      onClick={() => moveDraft('down')}
                      className="flex items-center justify-center gap-1.5 rounded border border-[#243040] bg-[#131C27] px-3 py-2 text-xs text-slate-200 hover:border-cyan-400 hover:text-white disabled:opacity-35"
                    >
                      <ArrowDown className="h-3.5 w-3.5" />
                      <span>{isEs ? 'Bajar' : 'Move down'}</span>
                    </button>
                    <button
                      type="button"
                      disabled={busy || selectedImgIdx <= 0}
                      onClick={() => moveDraft('top')}
                      className="flex items-center justify-center gap-1.5 rounded border border-[#243040] bg-[#131C27] px-3 py-2 text-xs text-slate-200 hover:border-cyan-400 hover:text-white disabled:opacity-35"
                    >
                      <ArrowUpToLine className="h-3.5 w-3.5" />
                      <span>#1</span>
                    </button>
                    <button
                      type="button"
                      disabled={busy || selectedImgIdx < 0}
                      onClick={markDraftDefault}
                      className="flex items-center justify-center gap-1.5 rounded border border-[#243040] bg-[#131C27] px-3 py-2 text-xs text-emerald-300 hover:border-emerald-400 disabled:opacity-35"
                    >
                      <Star className="h-3.5 w-3.5" />
                      <span>{isEs ? 'Por defecto' : 'Set default'}</span>
                    </button>
                    <button
                      type="button"
                      disabled={busy || selectedImgIdx < 0}
                      onClick={() => {
                        const target = draftImages[selectedImgIdx];
                        if (!target) return;
                        setEditingAliasTarget(target);
                        setEditingAliasText(target.alias ?? '');
                      }}
                      className="flex items-center justify-center gap-1.5 rounded border border-[#243040] bg-[#131C27] px-3 py-2 text-xs text-slate-200 hover:border-cyan-400 hover:text-white disabled:opacity-35"
                    >
                      <Pencil className="h-3.5 w-3.5" />
                      <span>Alias</span>
                    </button>
                    <button
                      type="button"
                      disabled={busy || selectedImgIdx < 0}
                      onClick={() => setRemoveTarget(draftImages[selectedImgIdx] ?? null)}
                      className="flex items-center justify-center gap-1.5 rounded border border-rose-500/40 bg-rose-950/30 px-3 py-2 text-xs text-rose-300 hover:border-rose-400 hover:text-white disabled:opacity-35"
                    >
                      <Trash2 className="h-3.5 w-3.5" />
                      <span>{isEs ? 'Eliminar' : 'Remove'}</span>
                    </button>
                  </div>
                </div>

                {/* Bottom Menu Settings Strip */}
                <div className="flex flex-wrap items-center gap-4 border-t border-[#1E2937] pt-4 text-xs">
                  <div className="flex items-center gap-2">
                    <span className="text-slate-400">{t.orderViewLabel}:</span>
                    <select
                      value={draftMenuConfig.menuMode}
                      onChange={e => {
                        setDraftMenuConfig(prev => ({ ...prev, menuMode: e.target.value as 'list' | 'tree' }));
                        setOrderDirty(true);
                      }}
                      className="rounded border border-[#243040] bg-[#131C27] px-2.5 py-1.5 text-white focus:border-cyan-400 focus:outline-none"
                    >
                      <option value="list">ListView</option>
                      <option value="tree">TreeView</option>
                    </select>
                  </div>

                  <div className="flex items-center gap-2">
                    <span className="text-slate-400">Timeout (s):</span>
                    <input
                      type="number"
                      min={0}
                      max={300}
                      value={draftMenuConfig.timeoutSec}
                      onChange={e => {
                        setDraftMenuConfig(prev => ({ ...prev, timeoutSec: Math.max(0, Number(e.target.value) || 0) }));
                        setOrderDirty(true);
                      }}
                      className="w-20 rounded border border-[#243040] bg-[#131C27] px-2.5 py-1.5 font-mono text-white focus:border-cyan-400 focus:outline-none"
                    />
                  </div>

                  <button
                    type="button"
                    disabled={busy}
                    onClick={handleSaveOrder}
                    className="ml-auto flex items-center gap-1.5 rounded bg-emerald-500 px-4 py-2 text-xs font-semibold text-slate-950 transition-colors hover:bg-emerald-400 disabled:opacity-40"
                  >
                    <Save className="h-3.5 w-3.5" />
                    <span>
                      {isEs ? 'Guardar en /ventoy/ventoy.json' : 'Save to /ventoy/ventoy.json'}
                      {orderDirty ? ' *' : ''}
                    </span>
                  </button>
                </div>
              </>
            ) : (
              <div className="rounded border border-[#1E2937] bg-[#0E151E] p-6 text-xs text-amber-300">
                {t.updateNone}
              </div>
            )}
          </div>
        )}

        {/* TAB 4: UNATTENDED INSTALLATIONS (PHASE 4) */}
        {tab === 'unattended' && (
          <div className="grid grid-cols-1 gap-6 xl:grid-cols-12">
            {/* Left: Profile Builder Form */}
            <div className="space-y-3.5 xl:col-span-7">
              <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
                <div className="sm:col-span-2">
                  <label className="mb-1 block text-xs text-slate-400">{isEs ? 'Pendrive Ventoy' : 'Ventoy USB Drive'}</label>
                  <select
                    value={unatDriveId}
                    onChange={e => setUnatDriveId(e.target.value)}
                    disabled={busy || installedDrives.length === 0}
                    className="w-full rounded border border-[#243040] bg-[#131C27] px-3 py-2 text-xs text-white focus:border-cyan-400 focus:outline-none"
                  >
                    {installedDrives.length === 0 ? (
                      <option value="">{t.updateNone}</option>
                    ) : (
                      installedDrives.map(d => (
                        <option key={d.id} value={d.id}>
                          {getDriveLetter(d, os)} - {d.name} ({d.images.length} ISOs)
                        </option>
                      ))
                    )}
                  </select>
                </div>

                <div>
                  <label className="mb-1 block text-xs text-slate-400">{isEs ? 'Imagen ISO destino' : 'Target ISO image'}</label>
                  <select
                    value={unatIso}
                    onChange={e => setUnatIso(e.target.value)}
                    disabled={busy || !activeUnatDrive || activeUnatDrive.images.length === 0}
                    className="w-full rounded border border-[#243040] bg-[#131C27] px-3 py-2 font-mono text-xs text-white focus:border-cyan-400 focus:outline-none"
                  >
                    {!activeUnatDrive || activeUnatDrive.images.length === 0 ? (
                      <option value="">{t.imgListEmpty}</option>
                    ) : (
                      activeUnatDrive.images.map(img => (
                        <option key={img.relativePath} value={img.relativePath}>
                          {img.relativePath}
                        </option>
                      ))
                    )}
                  </select>
                </div>

                <div>
                  <label className="mb-1 block text-xs text-slate-400">{isEs ? 'Plantilla de sistema operativo' : 'OS Template Family'}</label>
                  <select
                    value={unatOs}
                    onChange={e => setUnatOs(e.target.value as UnattendedOsFamily)}
                    disabled={busy}
                    className="w-full rounded border border-[#243040] bg-[#131C27] px-3 py-2 text-xs text-white focus:border-cyan-400 focus:outline-none"
                  >
                    {(Object.keys(UNATTENDED_OS_LABELS) as UnattendedOsFamily[]).map(k => (
                      <option key={k} value={k}>
                        {UNATTENDED_OS_LABELS[k]}
                      </option>
                    ))}
                  </select>
                </div>

                <div>
                  <label className="mb-1 block text-xs text-slate-400">Hostname</label>
                  <input
                    type="text"
                    value={unatHost}
                    onChange={e => setUnatHost(e.target.value)}
                    className="w-full rounded border border-[#243040] bg-[#131C27] px-3 py-1.5 font-mono text-xs text-white focus:border-cyan-400 focus:outline-none"
                  />
                </div>

                <div>
                  <label className="mb-1 block text-xs text-slate-400">{isEs ? 'Usuario administrador' : 'Admin username'}</label>
                  <input
                    type="text"
                    value={unatUser}
                    onChange={e => setUnatUser(e.target.value)}
                    className="w-full rounded border border-[#243040] bg-[#131C27] px-3 py-1.5 font-mono text-xs text-white focus:border-cyan-400 focus:outline-none"
                  />
                </div>

                <div>
                  <label className="mb-1 block text-xs text-slate-400">{isEs ? 'Contraseña inicial' : 'Initial password'}</label>
                  <input
                    type="text"
                    value={unatPass}
                    placeholder={isEs ? 'Vacía: se genera una aleatoria' : 'Empty: a random one is generated'}
                    onChange={e => setUnatPass(e.target.value)}
                    className="w-full rounded border border-[#243040] bg-[#131C27] px-3 py-1.5 font-mono text-xs text-white focus:border-cyan-400 focus:outline-none"
                  />
                </div>

                <div className="grid grid-cols-2 gap-2">
                  <div>
                    <label className="mb-1 block text-xs text-slate-400">Locale</label>
                    <input
                      type="text"
                      value={unatLocale}
                      onChange={e => setUnatLocale(e.target.value)}
                      className="w-full rounded border border-[#243040] bg-[#131C27] px-2.5 py-1.5 font-mono text-xs text-white focus:border-cyan-400 focus:outline-none"
                    />
                  </div>
                  <div>
                    <label className="mb-1 block text-xs text-slate-400">{isEs ? 'Teclado' : 'Keyboard'}</label>
                    <input
                      type="text"
                      value={unatKb}
                      onChange={e => setUnatKb(e.target.value)}
                      className="w-full rounded border border-[#243040] bg-[#131C27] px-2.5 py-1.5 font-mono text-xs text-white focus:border-cyan-400 focus:outline-none"
                    />
                  </div>
                </div>

                {(unatOs === 'win11' || unatOs === 'win10') && (
                  <div className="sm:col-span-2">
                    <label className="mb-1 block text-xs text-slate-400">
                      {isEs ? 'Clave de producto Windows (opcional)' : 'Windows Product Key (optional)'}
                    </label>
                    <input
                      type="text"
                      value={unatKey}
                      onChange={e => setUnatKey(e.target.value)}
                      placeholder="XXXXX-XXXXX-XXXXX-XXXXX-XXXXX"
                      className="w-full rounded border border-[#243040] bg-[#131C27] px-3 py-1.5 font-mono text-xs text-white placeholder-slate-500 focus:border-cyan-400 focus:outline-none"
                    />
                  </div>
                )}
              </div>

              <div className="flex flex-wrap gap-4 text-xs text-slate-200">
                {unatOs === 'win11' && (
                  <label className="flex cursor-pointer items-center gap-2">
                    <input
                      type="checkbox"
                      checked={unatBypassWin11}
                      onChange={e => setUnatBypassWin11(e.target.checked)}
                      className="h-4 w-4 accent-cyan-400"
                    />
                    <span>{isEs ? 'Omitir TPM / SecureBoot / RAM (LabConfig)' : 'Bypass TPM / SecureBoot / RAM (LabConfig)'}</span>
                  </label>
                )}
                {unatOs !== 'win11' && unatOs !== 'win10' && (
                  <label className="flex cursor-pointer items-center gap-2">
                    <input
                      type="checkbox"
                      checked={unatEnableSsh}
                      onChange={e => setUnatEnableSsh(e.target.checked)}
                      className="h-4 w-4 accent-cyan-400"
                    />
                    <span>{isEs ? 'Activar servidor OpenSSH' : 'Enable OpenSSH server'}</span>
                  </label>
                )}
              </div>

              <div className="rounded border border-[#1E2937] bg-[#070B10] px-3 py-2">
                <div className="mb-1 text-[11px] text-slate-500">CLI → ventoy2026:</div>
                <div className="break-all font-mono text-[11px] text-cyan-300">{buildUnattendedCliPreview()}</div>
              </div>

              <div className="flex flex-wrap items-center gap-2">
                <button
                  type="button"
                  disabled={busy || !activeUnatDrive || !unatIso}
                  onClick={handleCreateUnattended}
                  className="rounded-md bg-cyan-500 px-4 py-2 text-xs font-semibold text-slate-950 transition-colors hover:bg-cyan-400 disabled:opacity-40"
                >
                  {isEs ? 'Generar y vincular en auto_install' : 'Generate & bind to auto_install'}
                </button>
                <button
                  type="button"
                  onClick={() => {
                    const draft = buildUnattendedDraftConfig();
                    setPreviewScriptModal({ title: draft.scriptPath, content: draft.scriptContent });
                  }}
                  className="flex items-center gap-1.5 rounded border border-[#243040] bg-[#131C27] px-3 py-2 text-xs font-medium text-slate-200 hover:border-cyan-400 hover:text-white"
                >
                  <FileCode className="h-3.5 w-3.5" />
                  <span>{isEs ? 'Vista previa del script' : 'Preview script'}</span>
                </button>
              </div>
            </div>

            {/* Right: Assigned auto_install entries */}
            <div className="space-y-3 xl:col-span-5">
              <div className="flex items-center justify-between text-xs">
                <span className="font-semibold text-slate-200">
                  {isEs ? 'Plantillas vinculadas (auto_install)' : 'Linked templates (auto_install)'}
                </span>
                <span className="font-mono text-slate-400">
                  {activeUnatDrive?.unattended.length ?? 0}
                </span>
              </div>

              {!activeUnatDrive || activeUnatDrive.unattended.length === 0 ? (
                <div className="rounded border border-[#1E2937] bg-[#0E151E] p-4 text-xs text-amber-300">
                  {t.unatEmpty}
                </div>
              ) : (
                <div className="divide-y divide-[#1E2937] rounded border border-[#1E2937] bg-[#0E151E]">
                  {activeUnatDrive.unattended.map(item => (
                    <div key={item.imagePath} className="space-y-1.5 p-3 text-xs">
                      <div className="flex items-start justify-between gap-2">
                        <div className="min-w-0">
                          <div className="truncate font-mono font-semibold text-white">{item.imagePath}</div>
                          <div className="truncate font-mono text-[11px] text-cyan-300">{item.scriptPath}</div>
                          <div className="mt-1 text-[11px] text-slate-400">
                            {item.computerName} · {item.username} · {item.locale}
                          </div>
                        </div>
                        <div className="flex shrink-0 items-center gap-1.5">
                          <button
                            type="button"
                            onClick={() =>
                              setPreviewScriptModal({ title: item.scriptPath, content: item.scriptContent })
                            }
                            className="rounded border border-[#243040] bg-[#131C27] px-2 py-1 text-[11px] text-slate-200 hover:border-cyan-400"
                          >
                            {isEs ? 'Ver' : 'View'}
                          </button>
                          <button
                            type="button"
                            onClick={() => handleRemoveUnattended(item.imagePath)}
                            className="rounded border border-rose-500/40 bg-rose-950/30 p-1 text-rose-300 hover:border-rose-400"
                            title={isEs ? 'Eliminar' : 'Remove'}
                          >
                            <Trash2 className="h-3.5 w-3.5" />
                          </button>
                        </div>
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </div>
          </div>
        )}

        {/* TAB 5: OFFICIAL ISO CATALOG (5A), TRANSLATIONS (5B) & IT REPAIR / SUPPORT (7 & 8) */}
        {tab === 'catalog' && (
          <CatalogAndTranslationsPanel
            os={os}
            lang={lang}
            exeName={exeName}
            installedDrives={installedDrives}
            busy={busy}
            dryRun={dryRun}
            onRunCatalogDownload={(drive, ids, _pos, cliCmd, nextImages, nextMenuConfig) => {
              runProgressTask(
                cliCmd,
                [
                  {
                    pct: 20,
                    text: isEs
                      ? `Conectando con repositorios oficiales (${ids.length} ISO)...`
                      : `Connecting to official repositories (${ids.length} ISO)...`
                  },
                  {
                    pct: 60,
                    text: isEs
                      ? 'Descargando en streaming y calculando SHA-256...'
                      : 'Streaming download & verifying SHA-256...'
                  },
                  { pct: 90, text: t.imgAddStageJson },
                  {
                    pct: 100,
                    text: isEs
                      ? `${ids.length} ISO(s) oficiales instaladas y ordenadas en /ventoy/ventoy.json.`
                      : `${ids.length} official ISO(s) installed and ordered in /ventoy/ventoy.json.`
                  }
                ],
                () => {
                  if (!dryRun) {
                    onUpdateDriveImagesAndMenu(drive.id, nextImages, nextMenuConfig);
                  }
                }
              );
            }}
          />
        )}

        {/* TAB 6: HELP / CLI ARCHITECTURE */}
        {tab === 'help' && (
          <div className="max-w-3xl space-y-4 text-xs leading-relaxed text-slate-300">
            <h3 className="text-sm font-semibold text-white">
              {isEs ? 'Puente WinForms → ventoy2026.exe (CLI)' : 'WinForms → ventoy2026.exe CLI Bridge'}
            </h3>
            <p>
              {isEs
                ? 'Ventoy2026.WinForms (.NET 11) no duplica lógica de disco, ventoy.json, catálogo oficial ni plantillas desatendidas: cada botón invoca a ventoy2026.exe mediante ProcessStartInfo.ArgumentList usando --json y --json-progress, garantizando coherencia total entre la consola y la aplicación de escritorio.'
                : 'Ventoy2026.WinForms (.NET 11) never duplicates disk, ventoy.json, catalog, or unattended logic: every button invokes ventoy2026.exe via ProcessStartInfo.ArgumentList using --json and --json-progress, guaranteeing a single source of truth.'}
            </p>
            <div className="space-y-1.5 rounded border border-[#1E2937] bg-[#070B10] p-4 font-mono text-cyan-200">
              <div>{exeName} list --json</div>
              <div>{exeName} install --drive E: --partition mbr --fs exfat --cluster default --align4k true --yes --json-progress</div>
              <div>{exeName} update --all --yes --json-progress</div>
              <div>{exeName} images list --drive E: --json</div>
              <div>{exeName} menu order --drive E: --images &quot;/a.iso,/b.iso&quot; --default &quot;/a.iso&quot; --timeout 10 --mode list --json</div>
              <div>{exeName} unattended create --drive E: --image /Windows11.iso --os win11 --hostname CROKET-PC --user croket --locale es-ES --json</div>
              <div>{exeName} catalog list --json</div>
              <div>{exeName} catalog download --drive E: --ids ubuntu-24.04-desktop,debian-12-netinst --position top --json-progress</div>
              <div>{exeName} lang list --json</div>
              <div>{exeName} lang import --file pt-BR.crkwtranslation --json</div>
              <div>{exeName} repair install --drive E: --include-support --json-progress</div>
            </div>
          </div>
        )}
      </div>

      {/* Bottom Colored Progress Bar & Live CLI Strip */}
      <div className="shrink-0 space-y-2 border-t border-[#1E2937] bg-[#0E151E] px-4 py-3">
        <div className="relative h-5 overflow-hidden rounded border border-[#243040] bg-[#131C27]">
          <div
            className={`h-full transition-all duration-200 ${barFillClass}`}
            style={{ width: `${progressPct}%` }}
          />
          <div className="absolute inset-0 flex items-center justify-center font-mono text-[11px] font-bold tabular-nums text-white drop-shadow">
            {progressPct}%
          </div>
        </div>
        <div className="flex flex-wrap items-center justify-between gap-2 text-xs">
          <span className={progressError ? 'text-rose-400' : 'text-slate-200'}>{stageText}</span>
          <span className="truncate font-mono text-[11px] text-slate-400" title={lastCliCmd}>
            {lastCliCmd}
          </span>
        </div>
      </div>

      {/* IN-WINDOW MODALS (No browser alert/confirm) */}
      {confirmStep > 0 && selectedInstallDrive && (
        <div className="absolute inset-0 z-20 flex items-center justify-center bg-black/70 p-4">
          <div className="w-full max-w-md space-y-4 rounded-lg border border-rose-500/40 bg-[#0E151E] p-5">
            <div className="text-sm font-bold text-rose-300">
              {confirmStep === 1
                ? isEs
                  ? 'Confirmación 1 de 2'
                  : 'Confirmation 1 of 2'
                : isEs
                  ? 'Segunda confirmación obligatoria (2 de 2)'
                  : 'Mandatory double check (2 of 2)'}
            </div>
            <p className="text-xs leading-relaxed text-slate-200">
              {confirmStep === 1 ? t.confirm1 : t.confirm2}
            </p>
            <div className="rounded border border-[#1E2937] bg-[#070B10] px-3 py-2 font-mono text-xs text-cyan-300">
              {getDriveLetter(selectedInstallDrive, os)} — {selectedInstallDrive.name} ({selectedInstallDrive.sizeGb} GB)
            </div>
            <div className="flex justify-end gap-2">
              <button
                type="button"
                onClick={() => setConfirmStep(0)}
                className="rounded border border-[#243040] bg-[#131C27] px-3.5 py-1.5 text-xs text-slate-200 hover:text-white"
              >
                {t.no}
              </button>
              <button
                type="button"
                onClick={() => (confirmStep === 1 ? setConfirmStep(2) : handleConfirmedInstall())}
                className="rounded bg-rose-500 px-3.5 py-1.5 text-xs font-semibold text-white hover:bg-rose-400"
              >
                {confirmStep === 1 ? (isEs ? 'Sí, continuar' : 'Yes, continue') : (isEs ? 'Sí, instalar ahora' : 'Yes, install now')}
              </button>
            </div>
          </div>
        </div>
      )}

      {showAddModal && (
        <div className="absolute inset-0 z-20 flex items-center justify-center bg-black/70 p-4">
          <div className="w-full max-w-lg space-y-4 rounded-lg border border-[#243040] bg-[#0E151E] p-5">
            <div className="flex items-center justify-between">
              <div className="text-sm font-bold text-white">
                {isEs ? 'Añadir imagen arrancable (OpenFileDialog)' : 'Add bootable image (OpenFileDialog)'}
              </div>
              <button type="button" onClick={() => setShowAddModal(false)} className="text-slate-400 hover:text-white">
                <X className="h-4 w-4" />
              </button>
            </div>

            <div className="flex flex-wrap gap-1.5">
              {SAMPLE_LOCAL_IMAGES.map(s => (
                <button
                  key={s.fileName}
                  type="button"
                  onClick={() => {
                    setAddFilePath(os === 'windows' ? s.winPath : s.linuxPath);
                    setAddAlias(s.suggestedAlias);
                  }}
                  className="rounded border border-[#243040] bg-[#131C27] px-2 py-1 font-mono text-[11px] text-cyan-300 hover:border-cyan-400 hover:text-white"
                >
                  {s.fileName}
                </button>
              ))}
            </div>

            <div className="space-y-3 text-xs">
              <div>
                <label className="mb-1 block text-slate-400">{isEs ? 'Archivo local' : 'Local file'}</label>
                <input
                  type="text"
                  value={addFilePath}
                  onChange={e => setAddFilePath(e.target.value)}
                  className="w-full rounded border border-[#243040] bg-[#131C27] px-3 py-2 font-mono text-white focus:border-cyan-400 focus:outline-none"
                />
              </div>
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="mb-1 block text-slate-400">{isEs ? 'Subcarpeta destino' : 'Target subfolder'}</label>
                  <input
                    type="text"
                    value={addFolder}
                    onChange={e => setAddFolder(e.target.value)}
                    placeholder="ISO"
                    className="w-full rounded border border-[#243040] bg-[#131C27] px-3 py-2 font-mono text-white focus:border-cyan-400 focus:outline-none"
                  />
                </div>
                <div>
                  <label className="mb-1 block text-slate-400">{isEs ? 'Alias en menú' : 'Menu alias'}</label>
                  <input
                    type="text"
                    value={addAlias}
                    onChange={e => setAddAlias(e.target.value)}
                    className="w-full rounded border border-[#243040] bg-[#131C27] px-3 py-2 text-white focus:border-cyan-400 focus:outline-none"
                  />
                </div>
              </div>
            </div>

            <div className="flex justify-end gap-2">
              <button
                type="button"
                onClick={() => setShowAddModal(false)}
                className="rounded border border-[#243040] bg-[#131C27] px-3.5 py-1.5 text-xs text-slate-200 hover:text-white"
              >
                {isEs ? 'Cancelar' : 'Cancel'}
              </button>
              <button
                type="button"
                onClick={handleConfirmAddImage}
                className="rounded bg-cyan-500 px-4 py-1.5 text-xs font-semibold text-slate-950 hover:bg-cyan-400"
              >
                {isEs ? 'Copiar al pendrive' : 'Copy to USB'}
              </button>
            </div>
          </div>
        </div>
      )}

      {editingAliasTarget && (
        <div className="absolute inset-0 z-20 flex items-center justify-center bg-black/70 p-4">
          <div className="w-full max-w-md space-y-4 rounded-lg border border-[#243040] bg-[#0E151E] p-5 text-xs">
            <div className="text-sm font-bold text-white">{isEs ? 'Editar alias en el menú' : 'Edit menu alias'}</div>
            <div className="font-mono text-cyan-300">{editingAliasTarget.relativePath}</div>
            <input
              type="text"
              value={editingAliasText}
              onChange={e => setEditingAliasText(e.target.value)}
              className="w-full rounded border border-[#243040] bg-[#131C27] px-3 py-2 text-white focus:border-cyan-400 focus:outline-none"
            />
            <div className="flex justify-end gap-2">
              <button
                type="button"
                onClick={() => setEditingAliasTarget(null)}
                className="rounded border border-[#243040] bg-[#131C27] px-3 py-1.5 text-slate-200"
              >
                {isEs ? 'Cancelar' : 'Cancel'}
              </button>
              <button
                type="button"
                onClick={handleSaveAlias}
                className="rounded bg-cyan-500 px-4 py-1.5 font-semibold text-slate-950"
              >
                OK
              </button>
            </div>
          </div>
        </div>
      )}

      {removeTarget && (
        <div className="absolute inset-0 z-20 flex items-center justify-center bg-black/70 p-4">
          <div className="w-full max-w-md space-y-4 rounded-lg border border-rose-500/40 bg-[#0E151E] p-5 text-xs">
            <div className="text-sm font-bold text-rose-300">{t.imgRemoveHeader}</div>
            <p className="text-slate-200">{t.imgRemoveConfirm}</p>
            <div className="font-mono text-rose-200">{removeTarget.relativePath}</div>
            <div className="flex justify-end gap-2">
              <button
                type="button"
                onClick={() => setRemoveTarget(null)}
                className="rounded border border-[#243040] bg-[#131C27] px-3 py-1.5 text-slate-200"
              >
                {t.no}
              </button>
              <button
                type="button"
                onClick={handleConfirmRemove}
                className="rounded bg-rose-500 px-4 py-1.5 font-semibold text-white"
              >
                {t.yes}
              </button>
            </div>
          </div>
        </div>
      )}

      {showJsonModal && previewDriveForJson && (
        <div className="absolute inset-0 z-20 flex items-center justify-center bg-black/70 p-4">
          <div className="w-full max-w-lg space-y-3 rounded-lg border border-[#243040] bg-[#0E151E] p-5">
            <div className="flex items-center justify-between">
              <div className="font-mono text-xs font-bold text-cyan-300">
                /ventoy/ventoy.json — {getDriveLetter(previewDriveForJson, os)}
              </div>
              <button type="button" onClick={() => setShowJsonModal(false)} className="text-slate-400 hover:text-white">
                <X className="h-4 w-4" />
              </button>
            </div>
            <pre className="max-h-80 overflow-auto rounded border border-[#1E2937] bg-[#070B10] p-3.5 font-mono text-xs text-cyan-200">
              {buildVentoyJsonPreview(previewDriveForJson)}
            </pre>
          </div>
        </div>
      )}

      {previewScriptModal && (
        <div className="absolute inset-0 z-20 flex items-center justify-center bg-black/70 p-4">
          <div className="w-full max-w-2xl space-y-3 rounded-lg border border-[#243040] bg-[#0E151E] p-5">
            <div className="flex items-center justify-between">
              <div className="font-mono text-xs font-bold text-cyan-300">{previewScriptModal.title}</div>
              <button
                type="button"
                onClick={() => setPreviewScriptModal(null)}
                className="text-slate-400 hover:text-white"
              >
                <X className="h-4 w-4" />
              </button>
            </div>
            <pre className="max-h-96 overflow-auto rounded border border-[#1E2937] bg-[#070B10] p-3.5 font-mono text-xs text-cyan-200">
              {previewScriptModal.content}
            </pre>
          </div>
        </div>
      )}
    </div>
  );
};
