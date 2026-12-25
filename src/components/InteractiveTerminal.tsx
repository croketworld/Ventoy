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
  UNATTENDED_OS_LABELS,
  buildNativeBackendCommand,
  buildNativeUpdateCommand,
  buildUnattendedScriptPath,
  buildVentoyJsonPreview,
  extractFileName,
  formatImageSizeMb,
  formatMegabytes,
  generateUnattendedScript,
  getAvailableFileSystems,
  getDriveLetter,
  isSupportedImageFile,
  normalizeVentoyPath,
  parseReservedSpaceToMb,
  generateUnattendedPassword
} from '../types/ventoy';
import { LATEST_VENTOY_VERSION, STRINGS } from '../data/localization';

type Screen =
  | 'main'
  | 'install_step1'
  | 'install_step2'
  | 'install_step3'
  | 'install_step4'
  | 'install_step5'
  | 'install_step5_size'
  | 'install_step6'
  | 'install_step7'
  | 'install_confirm1'
  | 'install_confirm2'
  | 'install_running'
  | 'install_done'
  | 'update_menu'
  | 'update_running'
  | 'update_done'
  | 'images_select_drive'
  | 'images_hub'
  | 'images_list'
  | 'images_add_path'
  | 'images_add_folder'
  | 'images_add_alias'
  | 'images_copy_running'
  | 'images_copy_done'
  | 'images_order'
  | 'images_order_pick'
  | 'images_order_alias'
  | 'images_order_timeout'
  | 'images_remove'
  | 'images_remove_confirm'
  | 'images_json'
  | 'unattended_select_drive'
  | 'unattended_hub'
  | 'unattended_list'
  | 'unattended_pick_iso'
  | 'unattended_pick_os'
  | 'unattended_host'
  | 'unattended_user'
  | 'unattended_pass'
  | 'unattended_locale'
  | 'unattended_kb'
  | 'unattended_extra'
  | 'unattended_remove'
  | 'unattended_json'
  | 'language'
  | 'help'
  | 'exited';

type OrderActionMode = 'up' | 'down' | 'top' | 'default' | 'alias';

interface ProgressSnapshot {
  percent: number;
  stage: string;
  currentDriveLabel?: string;
  batchIndex?: number;
  batchTotal?: number;
}

interface InteractiveTerminalProps {
  os: HostOs;
  lang: AppLang;
  onChangeLang: (lang: AppLang) => void;
  hostDrives: SimulatedUsbDrive[];
  onDriveInstalled: (driveId: string, config: InstallConfig) => void;
  onDrivesUpdated: (driveIds: string[]) => void;
  onUpdateDriveImagesAndMenu: (
    driveId: string,
    images: BootImageItem[],
    menuConfig: VentoyMenuConfig
  ) => void;
  onUpdateDriveUnattended: (driveId: string, unattended: UnattendedConfig[]) => void;
  resetSignal: number;
}

export const InteractiveTerminal: React.FC<InteractiveTerminalProps> = ({
  os,
  lang,
  onChangeLang,
  hostDrives,
  onDriveInstalled,
  onDrivesUpdated,
  onUpdateDriveImagesAndMenu,
  onUpdateDriveUnattended,
  resetSignal
}) => {
  const t = STRINGS[lang];
  const [screen, setScreen] = useState<Screen>('main');
  const [inputVal, setInputVal] = useState('');
  const [errorMsg, setErrorMsg] = useState<string | null>(null);
  const [infoMsg, setInfoMsg] = useState<string | null>(null);

  // Scanned snapshot of drives so "Refresh list" genuinely discovers newly plugged USBs
  const [scannedDrives, setScannedDrives] = useState<SimulatedUsbDrive[]>(hostDrives);

  // Install wizard state
  const [selectedDrive, setSelectedDrive] = useState<SimulatedUsbDrive | null>(null);
  const [partitionStyle, setPartitionStyle] = useState<PartitionStyle>('MBR');
  const [fileSystem, setFileSystem] = useState<FileSystemType>('exFAT');
  const [clusterKey, setClusterKey] = useState<string>('default');
  const [reservedMb, setReservedMb] = useState<number>(0);
  const [align4Kb, setAlign4Kb] = useState<boolean>(true);

  // Phase 2: Image & Boot Order state
  const [managedDriveId, setManagedDriveId] = useState<string | null>(null);
  const [pendingImagePath, setPendingImagePath] = useState<string>('');
  const [pendingImageSizeMb, setPendingImageSizeMb] = useState<number>(2048);
  const [pendingSubFolder, setPendingSubFolder] = useState<string>('');
  const [pendingRemoveImage, setPendingRemoveImage] = useState<BootImageItem | null>(null);

  // Draft state for Boot Order Editor (persisted on Save)
  const [draftImages, setDraftImages] = useState<BootImageItem[]>([]);
  const [draftMenuConfig, setDraftMenuConfig] = useState<VentoyMenuConfig>({
    defaultImage: null,
    timeoutSec: 0,
    menuMode: 'list'
  });
  const [orderDirty, setOrderDirty] = useState<boolean>(false);
  const [orderActionMode, setOrderActionMode] = useState<OrderActionMode>('up');
  const [editingAliasIndex, setEditingAliasIndex] = useState<number>(0);

  // Phase 4: Unattended wizard draft state
  const [unatIsoPath, setUnatIsoPath] = useState<string>('');
  const [unatOsFamily, setUnatOsFamily] = useState<UnattendedOsFamily>('win11');
  const [unatHost, setUnatHost] = useState<string>('CROKET-PC');
  const [unatUser, setUnatUser] = useState<string>('croket');
  const [unatPass, setUnatPass] = useState<string>('');
  const [unatLocale, setUnatLocale] = useState<string>('es-ES');
  const [unatKb, setUnatKb] = useState<string>('es');
  const [unatPreviewScript, setUnatPreviewScript] = useState<string | null>(null);

  // Execution progress state
  const [progress, setProgress] = useState<ProgressSnapshot>({ percent: 0, stage: '' });
  const [lastNativeCmd, setLastNativeCmd] = useState<string>('');
  const [doneMessage, setDoneMessage] = useState<string>('');
  const [doneCancelled, setDoneCancelled] = useState<boolean>(false);

  const inputRef = useRef<HTMLInputElement>(null);
  const timerRef = useRef<number | null>(null);

  useEffect(() => {
    if (timerRef.current) {
      window.clearInterval(timerRef.current);
      timerRef.current = null;
    }
    setScreen('main');
    setErrorMsg(null);
    setInfoMsg(null);
    setInputVal('');
    setScannedDrives(hostDrives);
  }, [resetSignal]);

  useEffect(() => {
    if (screen === 'main') {
      setScannedDrives(hostDrives);
    }
  }, [os, screen, hostDrives]);

  const isRunningScreen =
    screen === 'install_running' ||
    screen === 'update_running' ||
    screen === 'images_copy_running';

  useEffect(() => {
    if (!isRunningScreen && screen !== 'exited') {
      inputRef.current?.focus();
    }
  }, [screen, errorMsg, infoMsg, isRunningScreen]);

  useEffect(() => {
    return () => {
      if (timerRef.current) window.clearInterval(timerRef.current);
    };
  }, []);

  const installedScannedDrives = scannedDrives.filter(d => d.isVentoyInstalled);
  const managedDrive = hostDrives.find(d => d.id === managedDriveId) ?? null;
  const availableFs = getAvailableFileSystems(os);

  const formatDriveLine = (d: SimulatedUsbDrive) => {
    const letter = getDriveLetter(d, os);
    const suffix = d.isVentoyInstalled
      ? d.ventoyVersion
        ? ` (${t.installedTag} v${d.ventoyVersion})`
        : ` (${t.installedTag})`
      : '';
    const imgCount = d.isVentoyInstalled
      ? ` · ${d.images.length} ${d.images.length === 1 ? 'ISO' : 'ISOs'}`
      : '';
    return `${letter} - ${d.name} (${d.sizeGb} GB)${suffix}${imgCount}`;
  };

  const openOrderEditor = (drive: SimulatedUsbDrive) => {
    setDraftImages(drive.images.map(img => ({ ...img })));
    setDraftMenuConfig({ ...drive.menuConfig });
    setOrderDirty(false);
    setScreen('images_order');
  };

  const applyDraftMove = (idx: number, direction: 'up' | 'down' | 'top') => {
    setDraftImages(prev => {
      if (idx < 0 || idx >= prev.length) return prev;
      const next = [...prev];
      if (direction === 'up' && idx > 0) {
        [next[idx - 1], next[idx]] = [next[idx], next[idx - 1]];
      } else if (direction === 'down' && idx < next.length - 1) {
        [next[idx + 1], next[idx]] = [next[idx], next[idx + 1]];
      } else if (direction === 'top' && idx > 0) {
        const [item] = next.splice(idx, 1);
        next.unshift(item);
      } else {
        return prev;
      }
      setOrderDirty(true);
      return next;
    });
  };

  const applyDraftDefault = (idx: number) => {
    const item = draftImages[idx];
    if (!item) return;
    setDraftMenuConfig(prev => ({ ...prev, defaultImage: item.relativePath }));
    setOrderDirty(true);
  };

  const runImageCopySimulation = (
    drive: SimulatedUsbDrive,
    sourcePath: string,
    sizeMb: number,
    subFolder: string,
    alias: string
  ) => {
    const fileName = extractFileName(sourcePath);
    const cleanSub = subFolder.trim().replace(/\\/g, '/').replace(/^\/+|\/+$/g, '');
    const relativePath = cleanSub
      ? normalizeVentoyPath(`${cleanSub}/${fileName}`)
      : normalizeVentoyPath(fileName);

    if (drive.images.some(img => img.relativePath.toLowerCase() === relativePath.toLowerCase())) {
      setErrorMsg(t.imgAlreadyExists);
      setScreen('images_add_path');
      return;
    }

    setScreen('images_copy_running');
    setErrorMsg(null);
    setInfoMsg(null);
    const driveLabel = getDriveLetter(drive, os);
    setLastNativeCmd(
      `ventoy2026 images add --drive ${driveLabel} --file "${sourcePath}"${cleanSub ? ` --folder ${cleanSub}` : ''}${alias ? ` --alias "${alias}"` : ''}`
    );

    const stages: { pct: number; stage: string }[] = [
      { pct: 12, stage: `${t.imgAddStageCopy}: ${fileName} (142.8 MB/s)` },
      { pct: 34, stage: `${t.imgAddStageCopy}: ${fileName} (158.4 MB/s)` },
      { pct: 58, stage: `${t.imgAddStageCopy}: ${fileName} (163.1 MB/s)` },
      { pct: 81, stage: `${t.imgAddStageCopy}: ${fileName} (155.9 MB/s)` },
      { pct: 95, stage: t.imgAddStageJson },
      { pct: 100, stage: t.stageDone }
    ];

    let idx = 0;
    setProgress({ percent: stages[0].pct, stage: stages[0].stage, currentDriveLabel: driveLabel });

    timerRef.current = window.setInterval(() => {
      idx += 1;
      if (idx < stages.length) {
        setProgress({
          percent: stages[idx].pct,
          stage: stages[idx].stage,
          currentDriveLabel: driveLabel
        });
      } else {
        if (timerRef.current) {
          window.clearInterval(timerRef.current);
          timerRef.current = null;
        }
        const newImg: BootImageItem = {
          relativePath,
          fileName,
          sizeMb,
          alias: alias.trim() || undefined
        };
        const updatedImages = [...drive.images, newImg];
        onUpdateDriveImagesAndMenu(drive.id, updatedImages, drive.menuConfig);
        setDoneMessage(`${t.imgAddSuccess} (${relativePath})`);
        setScreen('images_copy_done');
      }
    }, 280);
  };

  const runInstallSimulation = (drive: SimulatedUsbDrive, cfg: InstallConfig) => {
    setScreen('install_running');
    setErrorMsg(null);
    setInfoMsg(null);
    setDoneCancelled(false);
    const nativeCmd = buildNativeBackendCommand(drive, cfg, os);
    setLastNativeCmd(nativeCmd);

    const stages: { pct: number; stage: string }[] = [
      { pct: 8, stage: t.stageInit },
      { pct: 22, stage: t.stageUnmount },
      { pct: 42, stage: `${t.stagePartition} (${cfg.partitionStyle})` },
      { pct: 64, stage: `${t.stageFormat} (${cfg.fileSystem})` },
      { pct: 82, stage: t.stageBoot },
      { pct: 92, stage: t.stageAlign },
      { pct: 97, stage: t.stageSync },
      { pct: 100, stage: t.stageDone }
    ];

    let idx = 0;
    setProgress({ percent: stages[0].pct, stage: stages[0].stage, currentDriveLabel: getDriveLetter(drive, os) });

    timerRef.current = window.setInterval(() => {
      idx += 1;
      if (idx < stages.length) {
        setProgress({
          percent: stages[idx].pct,
          stage: stages[idx].stage,
          currentDriveLabel: getDriveLetter(drive, os)
        });
      } else {
        if (timerRef.current) {
          window.clearInterval(timerRef.current);
          timerRef.current = null;
        }
        onDriveInstalled(drive.id, cfg);
        setDoneMessage(`${t.installSuccess} (${getDriveLetter(drive, os)})`);
        setScreen('install_done');
      }
    }, 320);
  };

  const runUpdateSimulation = (targets: SimulatedUsbDrive[]) => {
    setScreen('update_running');
    setErrorMsg(null);
    setInfoMsg(null);
    const cmds = targets.map(d => buildNativeUpdateCommand(d, os));
    setLastNativeCmd(cmds.join(' && '));

    const stepsPerDrive = [
      { pct: 15, stage: t.stageInit },
      { pct: 40, stage: t.stageUnmount },
      { pct: 74, stage: t.stageBoot },
      { pct: 92, stage: t.stageSync },
      { pct: 100, stage: t.stageDone }
    ];

    let driveIdx = 0;
    let stepIdx = 0;

    setProgress({
      percent: stepsPerDrive[0].pct,
      stage: stepsPerDrive[0].stage,
      currentDriveLabel: getDriveLetter(targets[0], os),
      batchIndex: 1,
      batchTotal: targets.length
    });

    timerRef.current = window.setInterval(() => {
      stepIdx += 1;
      if (stepIdx >= stepsPerDrive.length) {
        driveIdx += 1;
        stepIdx = 0;
      }

      if (driveIdx >= targets.length) {
        if (timerRef.current) {
          window.clearInterval(timerRef.current);
          timerRef.current = null;
        }
        onDrivesUpdated(targets.map(d => d.id));
        setDoneMessage(
          targets.length > 1
            ? `${t.updateAllSuccess} (${targets.length} USB -> v${LATEST_VENTOY_VERSION})`
            : `${t.updateSuccess} (${getDriveLetter(targets[0], os)} -> v${LATEST_VENTOY_VERSION})`
        );
        setScreen('update_done');
        return;
      }

      const d = targets[driveIdx];
      setProgress({
        percent: stepsPerDrive[stepIdx].pct,
        stage: stepsPerDrive[stepIdx].stage,
        currentDriveLabel: getDriveLetter(d, os),
        batchIndex: driveIdx + 1,
        batchTotal: targets.length
      });
    }, 260);
  };

  const handleAction = (rawInput: string) => {
    const val = rawInput.trim();
    const low = val.toLowerCase();
    setErrorMsg(null);
    setInfoMsg(null);
    setInputVal('');

    switch (screen) {
      case 'main': {
        if (val === '1') {
          setScannedDrives(hostDrives);
          setPartitionStyle('MBR');
          setFileSystem('exFAT');
          setClusterKey('default');
          setReservedMb(0);
          setAlign4Kb(true);
          setScreen('install_step1');
        } else if (val === '2') {
          setScannedDrives(hostDrives);
          setScreen('update_menu');
        } else if (val === '3') {
          setScannedDrives(hostDrives);
          setScreen('images_select_drive');
        } else if (val === '4') {
          setScannedDrives(hostDrives);
          setScreen('unattended_select_drive');
        } else if (val === '5') {
          setScreen('language');
        } else if (val === '6') {
          setScreen('help');
        } else if (val === '7') {
          setScreen('exited');
        } else {
          setErrorMsg(t.invalidOption);
        }
        break;
      }

      case 'language': {
        if (val === '0') {
          setScreen('main');
        } else if (val === '1') {
          onChangeLang('es');
          setInfoMsg(STRINGS.es.langChanged);
          setScreen('main');
        } else if (val === '2') {
          onChangeLang('en');
          setInfoMsg(STRINGS.en.langChanged);
          setScreen('main');
        } else {
          setErrorMsg(t.invalidOption);
        }
        break;
      }

      case 'help': {
        if (val === '0' || val === '') {
          setScreen('main');
        } else {
          setErrorMsg(t.invalidOption);
        }
        break;
      }

      case 'update_menu': {
        if (val === '0') {
          setScreen('main');
          return;
        }
        const num = Number(val);
        const hasUpdateAll = installedScannedDrives.length > 1;
        const updateAllNum = installedScannedDrives.length + 1;

        if (Number.isInteger(num)) {
          if (hasUpdateAll && num === updateAllNum) {
            runUpdateSimulation(installedScannedDrives);
            return;
          }
          if (num >= 1 && num <= installedScannedDrives.length) {
            runUpdateSimulation([installedScannedDrives[num - 1]]);
            return;
          }
        }
        setErrorMsg(t.invalidOption);
        break;
      }

      // ===== PHASE 1: INSTALL WIZARD =====
      case 'install_step1': {
        if (val === '0') {
          setScreen('main');
          return;
        }
        const refreshIdx = scannedDrives.length + 1;
        const num = Number(val);
        if (Number.isInteger(num)) {
          if (num === refreshIdx) {
            setScannedDrives(hostDrives);
            setInfoMsg(lang === 'es' ? `Lista actualizada (${hostDrives.length} pendrives detectados).` : `List refreshed (${hostDrives.length} USB drives detected).`);
            return;
          }
          if (num >= 1 && num <= scannedDrives.length) {
            setSelectedDrive(scannedDrives[num - 1]);
            setScreen('install_step2');
            return;
          }
        }
        setErrorMsg(t.invalidOption);
        break;
      }

      case 'install_step2': {
        if (val === '0') setScreen('install_step1');
        else if (val === '' || val === '1') { setPartitionStyle('MBR'); setScreen('install_step3'); }
        else if (val === '2') { setPartitionStyle('GPT'); setScreen('install_step3'); }
        else setErrorMsg(t.invalidOption);
        break;
      }

      case 'install_step3': {
        if (val === '0') { setScreen('install_step2'); return; }
        if (val === '') { setFileSystem('exFAT'); setScreen('install_step4'); return; }
        const num = Number(val);
        if (Number.isInteger(num) && num >= 1 && num <= availableFs.length) {
          setFileSystem(availableFs[num - 1]);
          setScreen('install_step4');
        } else setErrorMsg(t.invalidOption);
        break;
      }

      case 'install_step4': {
        if (val === '0') { setScreen('install_step3'); return; }
        if (val === '') { setClusterKey('default'); setScreen('install_step5'); return; }
        const num = Number(val);
        if (Number.isInteger(num) && num >= 1 && num <= CLUSTER_OPTIONS.length) {
          setClusterKey(CLUSTER_OPTIONS[num - 1].key);
          setScreen('install_step5');
        } else setErrorMsg(t.invalidOption);
        break;
      }

      case 'install_step5': {
        if (val === '0') { setScreen('install_step4'); return; }
        if (val === '' || low === 'n' || low === 'no') {
          setReservedMb(0);
          setScreen('install_step6');
        } else if (low === 'y' || low === 'yes' || low === 's' || low === 'si' || low === 'sí') {
          setScreen('install_step5_size');
        } else setErrorMsg(t.invalidOption);
        break;
      }

      case 'install_step5_size': {
        if (val === '0') { setScreen('install_step5'); return; }
        const parsedMb = parseReservedSpaceToMb(val);
        if (parsedMb === null) { setErrorMsg(t.reserveInvalid); return; }
        const maxMb = selectedDrive ? selectedDrive.sizeGb * 1024 - 64 : 1024 * 64;
        if (parsedMb > maxMb) { setErrorMsg(t.reserveTooLarge); return; }
        setReservedMb(parsedMb);
        setScreen('install_step6');
        break;
      }

      case 'install_step6': {
        if (val === '0') { setScreen('install_step5'); return; }
        if (val === '' || low === 'y' || low === 'yes' || low === 's' || low === 'si' || low === 'sí') {
          setAlign4Kb(true);
          setScreen('install_step7');
        } else if (low === 'n' || low === 'no') {
          setAlign4Kb(false);
          setScreen('install_step7');
        } else setErrorMsg(t.invalidOption);
        break;
      }

      case 'install_step7': {
        if (val === '0') setScreen('install_step6');
        else if (val === '1') setScreen('install_confirm1');
        else setErrorMsg(t.invalidOption);
        break;
      }

      case 'install_confirm1': {
        if (val === '0') { setScreen('install_step7'); return; }
        if (low === 'y' || low === 'yes' || low === 's' || low === 'si' || low === 'sí') {
          setScreen('install_confirm2');
        } else if (val === '' || low === 'n' || low === 'no') {
          setDoneCancelled(true);
          setDoneMessage(t.installCancelled);
          setScreen('install_done');
        } else setErrorMsg(t.invalidOption);
        break;
      }

      case 'install_confirm2': {
        if (val === '0') { setScreen('install_step7'); return; }
        if (low === 'y' || low === 'yes' || low === 's' || low === 'si' || low === 'sí') {
          if (selectedDrive) {
            runInstallSimulation(selectedDrive, {
              driveId: selectedDrive.id,
              partitionStyle,
              fileSystem,
              clusterKey,
              reservedSpaceMb: reservedMb,
              align4Kb
            });
          }
        } else if (val === '' || low === 'n' || low === 'no') {
          setDoneCancelled(true);
          setDoneMessage(t.installCancelled);
          setScreen('install_done');
        } else setErrorMsg(t.invalidOption);
        break;
      }

      case 'install_done':
      case 'update_done': {
        setScannedDrives(hostDrives);
        setScreen('main');
        break;
      }

      // ===== PHASE 2: IMAGES & BOOT MENU ORDER =====
      case 'images_select_drive': {
        if (val === '0') { setScreen('main'); return; }
        const refreshIdx = installedScannedDrives.length + 1;
        const num = Number(val);
        if (Number.isInteger(num)) {
          if (num === refreshIdx) {
            setScannedDrives(hostDrives);
            setInfoMsg(
              lang === 'es'
                ? `Lista actualizada (${hostDrives.filter(d => d.isVentoyInstalled).length} pendrives con Ventoy).`
                : `List refreshed (${hostDrives.filter(d => d.isVentoyInstalled).length} Ventoy drives).`
            );
            return;
          }
          if (num >= 1 && num <= installedScannedDrives.length) {
            setManagedDriveId(installedScannedDrives[num - 1].id);
            setScreen('images_hub');
            return;
          }
        }
        setErrorMsg(t.invalidOption);
        break;
      }

      case 'images_hub': {
        if (!managedDrive) { setScreen('images_select_drive'); return; }
        if (val === '0') { setScannedDrives(hostDrives); setScreen('images_select_drive'); return; }
        if (val === '1') setScreen('images_list');
        else if (val === '2') {
          setPendingImagePath('');
          setPendingSubFolder('');
          setPendingImageSizeMb(2048);
          setScreen('images_add_path');
        } else if (val === '3') openOrderEditor(managedDrive);
        else if (val === '4') setScreen('images_remove');
        else if (val === '5') setScreen('images_json');
        else setErrorMsg(t.invalidOption);
        break;
      }

      case 'images_list':
      case 'images_json': {
        if (val === '0' || val === '') setScreen('images_hub');
        else setErrorMsg(t.invalidOption);
        break;
      }

      case 'images_add_path': {
        if (val === '0') { setScreen('images_hub'); return; }
        const sampleNum = Number(val);
        if (Number.isInteger(sampleNum) && sampleNum >= 1 && sampleNum <= SAMPLE_LOCAL_IMAGES.length) {
          const sample = SAMPLE_LOCAL_IMAGES[sampleNum - 1];
          setPendingImagePath(os === 'windows' ? sample.winPath : sample.linuxPath);
          setPendingImageSizeMb(sample.sizeMb);
          setScreen('images_add_folder');
          return;
        }
        if (!val) { setErrorMsg(t.invalidOption); return; }
        if (!isSupportedImageFile(val)) {
          setErrorMsg(t.imgUnsupportedExt);
          return;
        }
        const matchedSample = SAMPLE_LOCAL_IMAGES.find(
          s => s.fileName.toLowerCase() === extractFileName(val).toLowerCase()
        );
        setPendingImagePath(val);
        setPendingImageSizeMb(matchedSample?.sizeMb ?? 2480);
        setScreen('images_add_folder');
        break;
      }

      case 'images_add_folder': {
        if (val === '0') { setScreen('images_add_path'); return; }
        setPendingSubFolder(val === '/' ? '' : val);
        setScreen('images_add_alias');
        break;
      }

      case 'images_add_alias': {
        if (val === '0') { setScreen('images_add_folder'); return; }
        if (!managedDrive) { setScreen('images_select_drive'); return; }
        runImageCopySimulation(managedDrive, pendingImagePath, pendingImageSizeMb, pendingSubFolder, val);
        break;
      }

      case 'images_copy_done': {
        setScreen('images_hub');
        break;
      }

      case 'images_order': {
        if (!managedDrive) { setScreen('images_select_drive'); return; }
        if (val === '0') { setScreen('images_hub'); return; }
        if (draftImages.length === 0) {
          setErrorMsg(t.imgListEmpty);
          return;
        }
        if (val === '1') { setOrderActionMode('up'); setScreen('images_order_pick'); }
        else if (val === '2') { setOrderActionMode('down'); setScreen('images_order_pick'); }
        else if (val === '3') { setOrderActionMode('top'); setScreen('images_order_pick'); }
        else if (val === '4') { setOrderActionMode('default'); setScreen('images_order_pick'); }
        else if (val === '5') { setOrderActionMode('alias'); setScreen('images_order_pick'); }
        else if (val === '6') setScreen('images_order_timeout');
        else if (val === '7') {
          setDraftMenuConfig(prev => ({ ...prev, menuMode: prev.menuMode === 'list' ? 'tree' : 'list' }));
          setOrderDirty(true);
        } else if (val === '8') {
          onUpdateDriveImagesAndMenu(managedDrive.id, draftImages, draftMenuConfig);
          setOrderDirty(false);
          setInfoMsg(t.orderSaved);
        } else {
          setErrorMsg(t.invalidOption);
        }
        break;
      }

      case 'images_order_pick': {
        if (val === '0') { setScreen('images_order'); return; }
        const idx = Number(val) - 1;
        if (!Number.isInteger(idx) || idx < 0 || idx >= draftImages.length) {
          setErrorMsg(t.invalidOption);
          return;
        }
        if (orderActionMode === 'up' || orderActionMode === 'down' || orderActionMode === 'top') {
          applyDraftMove(idx, orderActionMode);
          setScreen('images_order');
        } else if (orderActionMode === 'default') {
          applyDraftDefault(idx);
          setScreen('images_order');
        } else if (orderActionMode === 'alias') {
          setEditingAliasIndex(idx);
          setScreen('images_order_alias');
        }
        break;
      }

      case 'images_order_alias': {
        if (val === '0') { setScreen('images_order'); return; }
        setDraftImages(prev =>
          prev.map((img, i) =>
            i === editingAliasIndex ? { ...img, alias: val || undefined } : img
          )
        );
        setOrderDirty(true);
        setScreen('images_order');
        break;
      }

      case 'images_order_timeout': {
        if (val === '0') {
          setDraftMenuConfig(prev => ({ ...prev, timeoutSec: 0 }));
          setOrderDirty(true);
          setScreen('images_order');
          return;
        }
        if (low === 'b' || low === 'back') { setScreen('images_order'); return; }
        const sec = Number(val);
        if (!Number.isInteger(sec) || sec < 0 || sec > 300) {
          setErrorMsg(t.invalidOption);
          return;
        }
        setDraftMenuConfig(prev => ({ ...prev, timeoutSec: sec }));
        setOrderDirty(true);
        setScreen('images_order');
        break;
      }

      case 'images_remove': {
        if (!managedDrive) { setScreen('images_select_drive'); return; }
        if (val === '0') { setScreen('images_hub'); return; }
        const idx = Number(val) - 1;
        if (Number.isInteger(idx) && idx >= 0 && idx < managedDrive.images.length) {
          setPendingRemoveImage(managedDrive.images[idx]);
          setScreen('images_remove_confirm');
        } else {
          setErrorMsg(t.invalidOption);
        }
        break;
      }

      case 'images_remove_confirm': {
        if (!managedDrive || !pendingRemoveImage) { setScreen('images_hub'); return; }
        if (val === '0' || val === '' || low === 'n' || low === 'no') {
          setPendingRemoveImage(null);
          setScreen('images_remove');
          return;
        }
        if (low === 'y' || low === 'yes' || low === 's' || low === 'si' || low === 'sí') {
          const nextImages = managedDrive.images.filter(
            img => img.relativePath !== pendingRemoveImage.relativePath
          );
          const nextDefault =
            managedDrive.menuConfig.defaultImage === pendingRemoveImage.relativePath
              ? null
              : managedDrive.menuConfig.defaultImage;
          onUpdateDriveImagesAndMenu(managedDrive.id, nextImages, {
            ...managedDrive.menuConfig,
            defaultImage: nextDefault
          });
          setPendingRemoveImage(null);
          setInfoMsg(t.imgRemoveSuccess);
          setScreen('images_hub');
        } else {
          setErrorMsg(t.invalidOption);
        }
        break;
      }

      // ===== PHASE 4: UNATTENDED INSTALLATIONS (AUTO_INSTALL) =====
      case 'unattended_select_drive': {
        if (val === '0') { setScreen('main'); return; }
        const refreshIdx = installedScannedDrives.length + 1;
        const num = Number(val);
        if (Number.isInteger(num)) {
          if (num === refreshIdx) {
            setScannedDrives(hostDrives);
            setInfoMsg(
              lang === 'es'
                ? `Lista actualizada (${hostDrives.filter(d => d.isVentoyInstalled).length} pendrives con Ventoy).`
                : `List refreshed (${hostDrives.filter(d => d.isVentoyInstalled).length} Ventoy drives).`
            );
            return;
          }
          if (num >= 1 && num <= installedScannedDrives.length) {
            setManagedDriveId(installedScannedDrives[num - 1].id);
            setUnatPreviewScript(null);
            setScreen('unattended_hub');
            return;
          }
        }
        setErrorMsg(t.invalidOption);
        break;
      }

      case 'unattended_hub': {
        if (!managedDrive) { setScreen('unattended_select_drive'); return; }
        if (val === '0') { setScannedDrives(hostDrives); setScreen('unattended_select_drive'); return; }
        if (val === '1') { setUnatPreviewScript(null); setScreen('unattended_list'); }
        else if (val === '2') { setScreen('unattended_pick_iso'); }
        else if (val === '3') { setScreen('unattended_remove'); }
        else if (val === '4') { setScreen('unattended_json'); }
        else setErrorMsg(t.invalidOption);
        break;
      }

      case 'unattended_list': {
        if (val === '0' || val === '') { setUnatPreviewScript(null); setScreen('unattended_hub'); return; }
        const idx = Number(val) - 1;
        if (managedDrive && Number.isInteger(idx) && idx >= 0 && idx < managedDrive.unattended.length) {
          setUnatPreviewScript(managedDrive.unattended[idx].scriptContent);
        } else {
          setErrorMsg(t.invalidOption);
        }
        break;
      }

      case 'unattended_json': {
        if (val === '0' || val === '') setScreen('unattended_hub');
        else setErrorMsg(t.invalidOption);
        break;
      }

      case 'unattended_pick_iso': {
        if (!managedDrive) { setScreen('unattended_select_drive'); return; }
        if (val === '0') { setScreen('unattended_hub'); return; }
        const idx = Number(val) - 1;
        if (Number.isInteger(idx) && idx >= 0 && idx < managedDrive.images.length) {
          setUnatIsoPath(managedDrive.images[idx].relativePath);
          setScreen('unattended_pick_os');
        } else {
          setErrorMsg(t.invalidOption);
        }
        break;
      }

      case 'unattended_pick_os': {
        if (val === '0') { setScreen('unattended_pick_iso'); return; }
        const map: Record<string, UnattendedOsFamily> = {
          '': 'win11',
          '1': 'win11',
          '2': 'win10',
          '3': 'ubuntu',
          '4': 'debian',
          '5': 'fedora'
        };
        const chosen = map[val];
        if (!chosen) { setErrorMsg(t.invalidOption); return; }
        setUnatOsFamily(chosen);
        setUnatLocale(lang === 'es' ? 'es-ES' : 'en-GB');
        setUnatKb(lang === 'es' ? 'es' : 'gb');
        setScreen('unattended_host');
        break;
      }

      case 'unattended_host': {
        if (val === '0') { setScreen('unattended_pick_os'); return; }
        setUnatHost(val || 'CROKET-PC');
        setScreen('unattended_user');
        break;
      }

      case 'unattended_user': {
        if (val === '0') { setScreen('unattended_host'); return; }
        setUnatUser(val || 'croket');
        setScreen('unattended_pass');
        break;
      }

      case 'unattended_pass': {
        if (val === '0') { setScreen('unattended_user'); return; }
        setUnatPass(val);
        setScreen('unattended_locale');
        break;
      }

      case 'unattended_locale': {
        if (val === '0') { setScreen('unattended_pass'); return; }
        setUnatLocale(val || (lang === 'es' ? 'es-ES' : 'en-GB'));
        setScreen('unattended_kb');
        break;
      }

      case 'unattended_kb': {
        if (val === '0') { setScreen('unattended_locale'); return; }
        setUnatKb(val || (lang === 'es' ? 'es' : 'gb'));
        setScreen('unattended_extra');
        break;
      }

      case 'unattended_extra': {
        if (!managedDrive) { setScreen('unattended_select_drive'); return; }
        if (val === '0') { setScreen('unattended_kb'); return; }
        const isYes = val === '' || low === 'y' || low === 'yes' || low === 's' || low === 'si' || low === 'sí';
        const isNo = low === 'n' || low === 'no';
        if (!isYes && !isNo) { setErrorMsg(t.invalidOption); return; }

        const bypassWin11 = unatOsFamily === 'win11' ? isYes : false;
        const enableSsh = unatOsFamily !== 'win11' && unatOsFamily !== 'win10' ? isYes : false;
        const password = unatPass || generateUnattendedPassword();
        const scriptPath = buildUnattendedScriptPath(unatIsoPath, unatOsFamily);
        const scriptContent = generateUnattendedScript({
          imagePath: unatIsoPath,
          osFamily: unatOsFamily,
          computerName: unatHost,
          username: unatUser,
          password,
          locale: unatLocale,
          keyboard: unatKb,
          bypassWin11,
          enableSsh,
          timeoutSec: 10
        });
        const entry: UnattendedConfig = {
          imagePath: unatIsoPath,
          osFamily: unatOsFamily,
          scriptPath,
          computerName: unatHost,
          username: unatUser,
          password,
          locale: unatLocale,
          keyboard: unatKb,
          bypassWin11,
          enableSsh,
          timeoutSec: 10,
          scriptContent
        };
        const nextList = [
          ...managedDrive.unattended.filter(u => u.imagePath.toLowerCase() !== unatIsoPath.toLowerCase()),
          entry
        ];
        onUpdateDriveUnattended(managedDrive.id, nextList);
        setInfoMsg(`${t.unatCreated} (${scriptPath})${unatPass ? '' : `. ${t.unatGeneratedPass} ${password}`}`);
        setScreen('unattended_hub');
        break;
      }

      case 'unattended_remove': {
        if (!managedDrive) { setScreen('unattended_select_drive'); return; }
        if (val === '0') { setScreen('unattended_hub'); return; }
        const idx = Number(val) - 1;
        if (Number.isInteger(idx) && idx >= 0 && idx < managedDrive.unattended.length) {
          const target = managedDrive.unattended[idx];
          const nextList = managedDrive.unattended.filter((_, i) => i !== idx);
          onUpdateDriveUnattended(managedDrive.id, nextList);
          setInfoMsg(`${t.unatRemoved} (${target.imagePath})`);
          setScreen('unattended_hub');
        } else {
          setErrorMsg(t.invalidOption);
        }
        break;
      }

      default:
        break;
    }
  };

  const renderProgressBarBlock = () => {
    const width = 34;
    const filled = Math.round((progress.percent / 100) * width);
    const empty = width - filled;
    const barColor =
      progress.percent >= 100
        ? 'text-emerald-400'
        : progress.percent >= 60
          ? 'text-cyan-400'
          : 'text-sky-400';

    return (
      <div className="my-4 space-y-2.5">
        {progress.batchTotal && progress.batchTotal > 1 && (
          <div className="text-xs text-amber-300">
            [{progress.batchIndex}/{progress.batchTotal}] {progress.currentDriveLabel}
          </div>
        )}
        <div className="flex flex-wrap items-center gap-3 text-sm">
          <span className="text-slate-400">[</span>
          <span className={`${barColor} tracking-tighter`}>
            {'█'.repeat(filled)}
            <span className="text-slate-700">{'░'.repeat(empty)}</span>
          </span>
          <span className="text-slate-400">]</span>
          <span className={`font-bold tabular-nums ${barColor}`}>
            {String(progress.percent).padStart(3, ' ')}%
          </span>
        </div>
        <div className="text-xs text-slate-300">{progress.stage}</div>
        {lastNativeCmd && (
          <div className="pt-2 text-xs text-slate-500">
            {t.backendExecuted}: <span className="text-slate-400">{lastNativeCmd}</span>
          </div>
        )}
      </div>
    );
  };

  const OptionRow: React.FC<{
    num: string | number;
    label: string;
    isDefault?: boolean;
    tone?: 'normal' | 'secondary' | 'back' | 'accent';
    onClickValue?: string;
  }> = ({ num, label, isDefault, tone = 'normal', onClickValue }) => {
    const numColor =
      tone === 'back'
        ? 'text-amber-400'
        : tone === 'secondary'
          ? 'text-slate-400'
          : tone === 'accent'
            ? 'text-emerald-400'
            : 'text-cyan-400';

    const textColor =
      tone === 'back'
        ? 'text-amber-300 group-hover:text-amber-200'
        : tone === 'secondary'
          ? 'text-slate-300 group-hover:text-white'
          : tone === 'accent'
            ? 'text-emerald-300 group-hover:text-emerald-200'
            : 'text-slate-100 group-hover:text-white';

    return (
      <button
        type="button"
        onClick={() => handleAction(onClickValue ?? String(num))}
        className="group flex w-full items-center gap-2 rounded px-2 py-1 text-left transition-colors hover:bg-white/5 focus-visible:outline-none focus-visible:ring-1 focus-visible:ring-cyan-400"
      >
        <span className={`shrink-0 font-semibold tabular-nums ${numColor}`}>[{num}]</span>
        <span className={textColor}>{label}</span>
        {isDefault && (
          <span className="text-xs text-emerald-400">({t.defaultTag})</span>
        )}
      </button>
    );
  };

  const getPromptLabel = (): string => {
    switch (screen) {
      case 'install_step2':
      case 'install_step3':
      case 'install_step4':
        return `${t.promptSelect} [1]`;
      case 'install_step5':
        return t.reservePrompt;
      case 'install_step5_size':
        return t.reserveSizePrompt;
      case 'install_step6':
        return t.alignPrompt;
      case 'install_confirm1':
      case 'install_confirm2':
      case 'images_remove_confirm':
        return '(Y/N) [N]';
      case 'install_done':
      case 'update_done':
      case 'images_copy_done':
        return t.continuePrompt;
      case 'images_add_path':
        return t.imgAddPathPrompt;
      case 'images_add_folder':
        return t.imgAddFolderPrompt;
      case 'images_add_alias':
        return t.imgAddAliasPrompt;
      case 'images_order_pick':
        return t.orderPickPrompt;
      case 'images_order_alias':
        return t.orderAliasPrompt;
      case 'images_order_timeout':
        return t.orderTimeoutPrompt;
      case 'unattended_host':
        return t.unatPromptHost;
      case 'unattended_user':
        return t.unatPromptUser;
      case 'unattended_pass':
        return t.unatPromptPass;
      case 'unattended_locale':
        return t.unatPromptLocale;
      case 'unattended_kb':
        return t.unatPromptKb;
      case 'unattended_extra':
        return unatOsFamily === 'win11' || unatOsFamily === 'win10'
          ? t.unatPromptBypass
          : t.unatPromptSsh;
      default:
        return t.promptSelect;
    }
  };

  const selectedClusterObj = CLUSTER_OPTIONS.find(c => c.key === clusterKey) ?? CLUSTER_OPTIONS[0];
  const selectedClusterLabel = lang === 'es' ? selectedClusterObj.labelEs : selectedClusterObj.labelEn;

  const suggestedSampleAlias = SAMPLE_LOCAL_IMAGES.find(
    s => s.fileName.toLowerCase() === extractFileName(pendingImagePath).toLowerCase()
  )?.suggestedAlias;

  return (
    <div
      className="flex h-full flex-col overflow-hidden rounded-lg border border-[#243040] bg-[#070B10]"
      onClick={() => inputRef.current?.focus()}
    >
      {/* Authentic Console Window Titlebar */}
      <div className="flex items-center justify-between border-b border-[#1E2937] bg-[#0E151E] px-4 py-2.5">
        <div className="flex items-center gap-2.5 text-xs text-slate-300">
          <img
            src="/assets/aistudio/Logo_44c49070.png"
            alt="Ventoy 2026 icon"
            referrerPolicy="no-referrer"
            className="h-4 w-4 rounded-full object-cover"
          />
          <span className="font-mono font-semibold text-slate-100">{t.appTitle}</span>
          <span className="text-slate-600">·</span>
          <span className="font-mono text-slate-400">
            {os === 'windows' ? 'ventoy2026.exe (Windows)' : './ventoy2026 (Linux)'}
          </span>
        </div>
        <span className="font-mono text-xs text-cyan-400">{t.appUrl}</span>
      </div>

      {/* Console Viewport */}
      <div className="flex-1 overflow-y-auto p-5 font-mono text-[13px] leading-relaxed text-slate-200 sm:p-6">
        {screen === 'exited' ? (
          <div className="flex h-full flex-col items-start justify-center space-y-4 py-12">
            <div className="text-cyan-400">{t.exitedTitle}</div>
            <div className="text-slate-400">{t.exitedBody}</div>
            <button
              type="button"
              onClick={() => {
                setScannedDrives(hostDrives);
                setScreen('main');
              }}
              className="rounded-md bg-cyan-500 px-4 py-2 font-sans text-xs font-semibold text-slate-950 transition-colors hover:bg-cyan-400"
            >
              {t.relaunchBtn}
            </button>
          </div>
        ) : (
          <div className="max-w-3xl space-y-4">
            {/* ASCII Box Header */}
            <div className="overflow-x-auto whitespace-pre text-cyan-400">
              <div>╔══════════════════════════════════════════════════════════════╗</div>
              <div>
                ║
                <span className="font-bold text-white">
                  {t.appTitle.padStart(Math.floor((62 + t.appTitle.length) / 2)).padEnd(62)}
                </span>
                ║
              </div>
              <div>
                ║
                <span className="text-cyan-300">
                  {t.appUrl.padStart(Math.floor((62 + t.appUrl.length) / 2)).padEnd(62)}
                </span>
                ║
              </div>
              <div>
                ║
                <span className="text-slate-400">
                  {t.appSubtitle.padStart(Math.floor((62 + t.appSubtitle.length) / 2)).padEnd(62)}
                </span>
                ║
              </div>
              <div>╚══════════════════════════════════════════════════════════════╝</div>
            </div>

            {infoMsg && <div className="text-emerald-400">✓ {infoMsg}</div>}
            {errorMsg && <div className="text-rose-400">✗ {errorMsg}</div>}

            {/* MAIN MENU */}
            {screen === 'main' && (
              <div className="space-y-1">
                <div className="mb-2 font-semibold text-amber-300">{t.mainMenuHeader}</div>
                <OptionRow num={1} label={t.optInstall} />
                <OptionRow num={2} label={t.optUpdate} />
                <OptionRow num={3} label={t.optImages} tone="accent" />
                <OptionRow num={4} label={t.optUnattended} tone="accent" />
                <OptionRow num={5} label={t.optLanguage} />
                <OptionRow num={6} label={t.optHelp} />
                <OptionRow num={7} label={t.optExit} />
              </div>
            )}

            {/* LANGUAGE MENU */}
            {screen === 'language' && (
              <div className="space-y-1">
                <div className="mb-2 font-semibold text-amber-300">{t.langHeader}</div>
                <OptionRow num={1} label="Español" isDefault={lang === 'es'} />
                <OptionRow num={2} label="English" isDefault={lang === 'en'} />
                <div className="pt-2">
                  <OptionRow num={0} label={`← ${t.backOption}`} tone="back" />
                </div>
              </div>
            )}

            {/* HELP SCREEN */}
            {screen === 'help' && (
              <div className="space-y-3">
                <div className="font-semibold text-amber-300">{t.helpHeader}</div>
                <p className="text-slate-300">{t.helpIntro}</p>
                <p className="text-slate-300">{t.helpInteractive}</p>
                <div className="pt-1 font-semibold text-cyan-300">{t.helpCommandsTitle}</div>
                <div className="space-y-1.5 rounded border border-[#1E2937] bg-[#0B1117] p-3 text-xs text-slate-300">
                  <div><span className="text-emerald-400">ventoy2026 list</span> [--installed-only] [--json]</div>
                  <div><span className="text-emerald-400">ventoy2026 install</span> --drive &lt;{os === 'windows' ? 'E:' : '/dev/sdb'}&gt; [--partition mbr|gpt] [--fs exfat|ntfs|fat32|udf{os === 'linux' ? '|ext4|btrfs|xfs' : ''}] [--cluster default|2kb..32mb] [--reserve 1gb|512mb] [--align4k true|false] [--yes]</div>
                  <div><span className="text-emerald-400">ventoy2026 update</span> --drive &lt;{os === 'windows' ? 'E:' : '/dev/sdb'}&gt; | --all [--yes]</div>
                  <div><span className="text-emerald-400">ventoy2026 images list</span> --drive &lt;{os === 'windows' ? 'E:' : '/dev/sdb'}&gt; [--json]</div>
                  <div><span className="text-emerald-400">ventoy2026 images add</span> --drive &lt;{os === 'windows' ? 'E:' : '/dev/sdb'}&gt; --file &lt;ruta.iso&gt; [--folder ISO] [--alias &quot;Nombre&quot;]</div>
                  <div><span className="text-emerald-400">ventoy2026 images remove</span> --drive &lt;{os === 'windows' ? 'E:' : '/dev/sdb'}&gt; --image &lt;/archivo.iso&gt; [--yes]</div>
                  <div><span className="text-emerald-400">ventoy2026 menu show</span> --drive &lt;{os === 'windows' ? 'E:' : '/dev/sdb'}&gt; [--json]</div>
                  <div><span className="text-emerald-400">ventoy2026 menu order</span> --drive &lt;{os === 'windows' ? 'E:' : '/dev/sdb'}&gt; --images &quot;/a.iso,/b.iso&quot; [--default &quot;/a.iso&quot;] [--timeout 10] [--mode list|tree]</div>
                  <div><span className="text-emerald-400">ventoy2026 menu alias</span> --drive &lt;{os === 'windows' ? 'E:' : '/dev/sdb'}&gt; --image &lt;/a.iso&gt; --alias &quot;Ubuntu 24.04&quot;</div>
                  <div><span className="text-emerald-400">ventoy2026 unattended list</span> --drive &lt;{os === 'windows' ? 'E:' : '/dev/sdb'}&gt; [--json]</div>
                  <div><span className="text-emerald-400">ventoy2026 unattended create</span> --drive &lt;{os === 'windows' ? 'E:' : '/dev/sdb'}&gt; --image &lt;/win11.iso&gt; --os &lt;win11|win10|ubuntu|debian|fedora&gt; [--hostname CROKET-PC] [--user croket] [--locale es-ES]</div>
                  <div><span className="text-emerald-400">ventoy2026 unattended remove</span> --drive &lt;{os === 'windows' ? 'E:' : '/dev/sdb'}&gt; --image &lt;/win11.iso&gt; [--yes]</div>
                </div>
                <div className="pt-2">
                  <OptionRow num={0} label={`← ${t.backOption}`} tone="back" />
                </div>
              </div>
            )}

            {/* UPDATE MENU */}
            {screen === 'update_menu' && (
              <div className="space-y-1">
                <div className="mb-2 font-semibold text-amber-300">{t.updateHeader}</div>
                {installedScannedDrives.length === 0 ? (
                  <div className="py-2 text-amber-300">! {t.updateNone}</div>
                ) : (
                  <>
                    <div className="pb-1 text-slate-400">{t.updateHint}</div>
                    {installedScannedDrives.map((d, idx) => (
                      <OptionRow key={d.id} num={idx + 1} label={formatDriveLine(d)} />
                    ))}
                    {installedScannedDrives.length > 1 && (
                      <div className="pt-2">
                        <OptionRow
                          num={installedScannedDrives.length + 1}
                          label={`${t.updateAll} (${installedScannedDrives.length})`}
                          tone="accent"
                        />
                      </div>
                    )}
                  </>
                )}
                <div className="pt-2">
                  <OptionRow num={0} label={`← ${t.backOption}`} tone="back" />
                </div>
              </div>
            )}

            {/* PHASE 2: SELECT VENTOY DRIVE */}
            {screen === 'images_select_drive' && (
              <div className="space-y-1">
                <div className="mb-2 font-semibold text-amber-300">{t.imgSelectHeader}</div>
                {installedScannedDrives.length === 0 ? (
                  <div className="py-2 text-amber-300">! {t.updateNone}</div>
                ) : (
                  <>
                    <div className="pb-1 text-slate-400">{t.imgSelectHint}</div>
                    {installedScannedDrives.map((d, idx) => (
                      <OptionRow key={d.id} num={idx + 1} label={formatDriveLine(d)} />
                    ))}
                  </>
                )}
                <div className="pt-2">
                  <OptionRow num={installedScannedDrives.length + 1} label={t.refreshList} tone="secondary" />
                </div>
                <div className="pt-1">
                  <OptionRow num={0} label={`← ${t.backOption}`} tone="back" />
                </div>
              </div>
            )}

            {/* PHASE 2: DRIVE IMAGE & BOOT MENU HUB */}
            {screen === 'images_hub' && managedDrive && (
              <div className="space-y-1">
                <div className="mb-2 font-semibold text-amber-300">
                  {t.imgHubHeader} — {getDriveLetter(managedDrive, os)} ({managedDrive.name})
                </div>
                <div className="pb-2 text-xs text-slate-400">
                  {managedDrive.images.length} {managedDrive.images.length === 1 ? 'imagen' : 'imágenes'} · {t.orderViewLabel}: {managedDrive.menuConfig.menuMode === 'tree' ? t.orderModeTree : t.orderModeList} · {t.orderTimeoutLabel}: {managedDrive.menuConfig.timeoutSec > 0 ? `${managedDrive.menuConfig.timeoutSec}s` : t.orderTimeoutOff}
                </div>
                <OptionRow num={1} label={t.imgHubList} />
                <OptionRow num={2} label={t.imgHubAdd} tone="accent" />
                <OptionRow num={3} label={t.imgHubOrder} />
                <OptionRow num={4} label={t.imgHubRemove} />
                <OptionRow num={5} label={t.imgHubJson} tone="secondary" />
                <div className="pt-2">
                  <OptionRow num={0} label={`← ${t.backOption}`} tone="back" />
                </div>
              </div>
            )}

            {/* PHASE 2: LIST IMAGES */}
            {screen === 'images_list' && managedDrive && (
              <div className="space-y-2">
                <div className="font-semibold text-amber-300">
                  {t.imgListHeader} — {getDriveLetter(managedDrive, os)}
                </div>
                {managedDrive.images.length === 0 ? (
                  <div className="py-2 text-amber-300">! {t.imgListEmpty}</div>
                ) : (
                  <div className="divide-y divide-[#1E2937] rounded border border-[#1E2937] bg-[#0B1117] px-3 py-1">
                    {managedDrive.images.map((img, i) => {
                      const isDef = managedDrive.menuConfig.defaultImage === img.relativePath;
                      return (
                        <div key={img.relativePath} className="flex flex-wrap items-baseline justify-between gap-2 py-2 text-xs">
                          <div className="flex items-baseline gap-2">
                            <span className="font-semibold tabular-nums text-cyan-400">#{i + 1}</span>
                            <span className="text-white">{img.alias ? `${img.alias}` : img.fileName}</span>
                            <span className="text-slate-500">{img.relativePath}</span>
                          </div>
                          <div className="flex items-center gap-3 tabular-nums">
                            {isDef && <span className="font-semibold text-emerald-400">★ {t.imgDefaultBadge}</span>}
                            <span className="text-slate-400">{formatImageSizeMb(img.sizeMb)}</span>
                          </div>
                        </div>
                      );
                    })}
                  </div>
                )}
                <div className="pt-2">
                  <OptionRow num={0} label={`← ${t.backOption}`} tone="back" />
                </div>
              </div>
            )}

            {/* PHASE 2: ADD IMAGE — STEP 1: FILE PATH OR SAMPLE PICKER */}
            {screen === 'images_add_path' && managedDrive && (
              <div className="space-y-2">
                <div className="font-semibold text-amber-300">
                  {t.imgAddHeader} — {getDriveLetter(managedDrive, os)}
                </div>
                <div className="text-xs text-slate-400">{t.imgAddPathPrompt}</div>
                <div className="space-y-0.5 pt-1">
                  {SAMPLE_LOCAL_IMAGES.map((sample, idx) => (
                    <OptionRow
                      key={sample.fileName}
                      num={idx + 1}
                      label={`${sample.fileName} (${formatImageSizeMb(sample.sizeMb)}) — ${sample.suggestedAlias}`}
                    />
                  ))}
                </div>
                <div className="pt-2">
                  <OptionRow num={0} label={`← ${t.backOption}`} tone="back" />
                </div>
              </div>
            )}

            {/* PHASE 2: ADD IMAGE — STEP 2: SUBFOLDER */}
            {screen === 'images_add_folder' && managedDrive && (
              <div className="space-y-2">
                <div className="font-semibold text-amber-300">
                  {t.imgAddHeader} — {getDriveLetter(managedDrive, os)}
                </div>
                <div className="text-xs text-slate-300">
                  {lang === 'es' ? 'Archivo seleccionado' : 'Selected file'}:{' '}
                  <span className="text-cyan-300">{pendingImagePath}</span> ({formatImageSizeMb(pendingImageSizeMb)})
                </div>
                <div className="text-slate-300">{t.imgAddFolderPrompt}</div>
                <div className="flex flex-wrap gap-2 pt-1">
                  {[
                    { label: '/ (raíz)', value: '/' },
                    { label: '/ISO', value: 'ISO' },
                    { label: '/ISO/Linux', value: 'ISO/Linux' },
                    { label: '/ISO/Windows', value: 'ISO/Windows' }
                  ].map(preset => (
                    <button
                      key={preset.label}
                      type="button"
                      onClick={() => handleAction(preset.value)}
                      className="rounded border border-[#243040] bg-[#0F1722] px-2.5 py-1 text-xs text-cyan-300 transition-colors hover:border-cyan-500/60 hover:text-white"
                    >
                      {preset.label}
                    </button>
                  ))}
                </div>
                <div className="pt-2">
                  <OptionRow num={0} label={`← ${t.backOption}`} tone="back" />
                </div>
              </div>
            )}

            {/* PHASE 2: ADD IMAGE — STEP 3: OPTIONAL ALIAS */}
            {screen === 'images_add_alias' && managedDrive && (
              <div className="space-y-2">
                <div className="font-semibold text-amber-300">
                  {t.imgAddHeader} — {getDriveLetter(managedDrive, os)}
                </div>
                <div className="text-xs text-slate-300">
                  {lang === 'es' ? 'Destino' : 'Target'}:{' '}
                  <span className="text-cyan-300">
                    {pendingSubFolder
                      ? normalizeVentoyPath(`${pendingSubFolder}/${extractFileName(pendingImagePath)}`)
                      : normalizeVentoyPath(extractFileName(pendingImagePath))}
                  </span>
                </div>
                <div className="text-slate-300">{t.imgAddAliasPrompt}</div>
                <div className="flex flex-wrap gap-2 pt-1">
                  {suggestedSampleAlias && (
                    <button
                      type="button"
                      onClick={() => handleAction(suggestedSampleAlias)}
                      className="rounded border border-emerald-500/40 bg-emerald-950/30 px-2.5 py-1 text-xs text-emerald-300 transition-colors hover:border-emerald-400 hover:text-white"
                    >
                      {suggestedSampleAlias}
                    </button>
                  )}
                  <button
                    type="button"
                    onClick={() => handleAction('')}
                    className="rounded border border-[#243040] bg-[#0F1722] px-2.5 py-1 text-xs text-slate-300 transition-colors hover:border-cyan-500/60 hover:text-white"
                  >
                    {lang === 'es' ? 'Sin alias (usar nombre de archivo)' : 'No alias (use filename)'}
                  </button>
                </div>
                <div className="pt-2">
                  <OptionRow num={0} label={`← ${t.backOption}`} tone="back" />
                </div>
              </div>
            )}

            {/* PHASE 2: BOOT MENU LOAD ORDER EDITOR */}
            {(screen === 'images_order' ||
              screen === 'images_order_pick' ||
              screen === 'images_order_alias' ||
              screen === 'images_order_timeout') &&
              managedDrive && (
                <div className="space-y-3">
                  <div className="font-semibold text-amber-300">
                    {t.orderHeader} — {getDriveLetter(managedDrive, os)}
                  </div>
                  <div className="text-xs text-cyan-300">
                    {t.orderViewLabel}: {draftMenuConfig.menuMode === 'tree' ? t.orderModeTree : t.orderModeList} · {t.orderTimeoutLabel}: {draftMenuConfig.timeoutSec > 0 ? `${draftMenuConfig.timeoutSec}s` : t.orderTimeoutOff} · {t.orderDefaultLabel}: {draftMenuConfig.defaultImage ?? t.orderDefaultFirst}
                  </div>

                  {draftImages.length === 0 ? (
                    <div className="py-2 text-amber-300">! {t.imgListEmpty}</div>
                  ) : (
                    <div className="divide-y divide-[#1E2937] rounded border border-[#1E2937] bg-[#0B1117] px-3 py-1">
                      {draftImages.map((img, i) => {
                        const isDef = draftMenuConfig.defaultImage === img.relativePath;
                        return (
                          <div key={img.relativePath} className="flex flex-wrap items-center justify-between gap-2 py-2 text-xs">
                            <div className="flex min-w-0 items-baseline gap-2">
                              <span className="shrink-0 font-bold tabular-nums text-cyan-400">#{i + 1}</span>
                              <span className="truncate text-white">
                                {img.alias ? img.alias : img.fileName}
                              </span>
                              <span className="hidden truncate text-slate-500 sm:inline">{img.relativePath}</span>
                              {isDef && <span className="shrink-0 font-semibold text-emerald-400">★ {t.imgDefaultBadge}</span>}
                            </div>

                            {screen === 'images_order' && (
                              <div className="flex shrink-0 items-center gap-1">
                                <button
                                  type="button"
                                  disabled={i === 0}
                                  onClick={() => applyDraftMove(i, 'up')}
                                  className="rounded border border-[#243040] px-1.5 py-0.5 text-[11px] text-slate-300 hover:border-cyan-400 hover:text-white disabled:opacity-30"
                                  title={t.orderMoveUp}
                                >
                                  ↑
                                </button>
                                <button
                                  type="button"
                                  disabled={i === draftImages.length - 1}
                                  onClick={() => applyDraftMove(i, 'down')}
                                  className="rounded border border-[#243040] px-1.5 py-0.5 text-[11px] text-slate-300 hover:border-cyan-400 hover:text-white disabled:opacity-30"
                                  title={t.orderMoveDown}
                                >
                                  ↓
                                </button>
                                <button
                                  type="button"
                                  onClick={() => applyDraftDefault(i)}
                                  className={`rounded border px-1.5 py-0.5 text-[11px] transition-colors ${
                                    isDef
                                      ? 'border-emerald-500/60 text-emerald-300'
                                      : 'border-[#243040] text-slate-400 hover:border-emerald-400 hover:text-emerald-300'
                                  }`}
                                  title={t.orderSetDefault}
                                >
                                  ★
                                </button>
                              </div>
                            )}
                          </div>
                        );
                      })}
                    </div>
                  )}

                  {screen === 'images_order' && (
                    <div className="space-y-0.5">
                      <div className="grid grid-cols-1 gap-x-4 sm:grid-cols-2">
                        <OptionRow num={1} label={t.orderMoveUp} />
                        <OptionRow num={2} label={t.orderMoveDown} />
                        <OptionRow num={3} label={t.orderMoveTop} />
                        <OptionRow num={4} label={t.orderSetDefault} />
                        <OptionRow num={5} label={t.orderEditAlias} />
                        <OptionRow num={6} label={t.orderSetTimeout} />
                        <OptionRow num={7} label={t.orderToggleMode} />
                        <OptionRow
                          num={8}
                          label={`${t.orderSave}${orderDirty ? ' *' : ''}`}
                          tone="accent"
                        />
                      </div>
                      <div className="pt-2">
                        <OptionRow num={0} label={`← ${t.backOption}`} tone="back" />
                      </div>
                    </div>
                  )}

                  {screen === 'images_order_pick' && (
                    <div className="space-y-2">
                      <div className="text-slate-300">{t.orderPickPrompt}</div>
                      <div className="flex flex-wrap gap-1.5">
                        {draftImages.map((img, i) => (
                          <button
                            key={img.relativePath}
                            type="button"
                            onClick={() => handleAction(String(i + 1))}
                            className="rounded border border-[#243040] bg-[#0F1722] px-2.5 py-1 text-xs text-cyan-300 hover:border-cyan-400 hover:text-white"
                          >
                            #{i + 1} {img.fileName}
                          </button>
                        ))}
                      </div>
                      <OptionRow num={0} label={`← ${t.backOption}`} tone="back" />
                    </div>
                  )}

                  {screen === 'images_order_alias' && draftImages[editingAliasIndex] && (
                    <div className="space-y-2">
                      <div className="text-slate-300">
                        {t.orderAliasPrompt}: <span className="text-cyan-300">{draftImages[editingAliasIndex].relativePath}</span>
                      </div>
                      <OptionRow num={0} label={`← ${t.backOption}`} tone="back" />
                    </div>
                  )}

                  {screen === 'images_order_timeout' && (
                    <div className="space-y-2">
                      <div className="text-slate-300">{t.orderTimeoutPrompt}</div>
                      <div className="flex flex-wrap gap-2">
                        {[0, 5, 10, 15, 30].map(sec => (
                          <button
                            key={sec}
                            type="button"
                            onClick={() => handleAction(String(sec))}
                            className="rounded border border-[#243040] bg-[#0F1722] px-2.5 py-1 text-xs text-cyan-300 hover:border-cyan-400 hover:text-white"
                          >
                            {sec === 0 ? `0 (${t.orderTimeoutOff})` : `${sec}s`}
                          </button>
                        ))}
                      </div>
                      <OptionRow num="b" label={`← ${t.backOption}`} tone="back" onClickValue="back" />
                    </div>
                  )}
                </div>
              )}

            {/* PHASE 2: REMOVE IMAGE */}
            {screen === 'images_remove' && managedDrive && (
              <div className="space-y-1">
                <div className="mb-2 font-semibold text-amber-300">
                  {t.imgRemoveHeader} — {getDriveLetter(managedDrive, os)}
                </div>
                {managedDrive.images.length === 0 ? (
                  <div className="py-2 text-amber-300">! {t.imgListEmpty}</div>
                ) : (
                  managedDrive.images.map((img, i) => (
                    <OptionRow
                      key={img.relativePath}
                      num={i + 1}
                      label={`${img.relativePath} (${formatImageSizeMb(img.sizeMb)})`}
                    />
                  ))
                )}
                <div className="pt-2">
                  <OptionRow num={0} label={`← ${t.backOption}`} tone="back" />
                </div>
              </div>
            )}

            {screen === 'images_remove_confirm' && pendingRemoveImage && (
              <div className="space-y-2">
                <div className="font-semibold text-amber-300">{t.imgRemoveHeader}</div>
                <div className="rounded border border-rose-500/40 bg-rose-950/20 p-3 text-rose-200">
                  ! {t.imgRemoveConfirm}
                  <div className="mt-1 text-xs text-rose-300">
                    {pendingRemoveImage.relativePath} ({formatImageSizeMb(pendingRemoveImage.sizeMb)})
                  </div>
                </div>
                <OptionRow num="Y" label={t.yes} onClickValue="y" />
                <OptionRow num="N" label={t.no} isDefault onClickValue="n" />
                <div className="pt-1">
                  <OptionRow num={0} label={`← ${t.backOption}`} tone="back" />
                </div>
              </div>
            )}

            {/* PHASE 2: VENTOY.JSON PREVIEW */}
            {screen === 'images_json' && managedDrive && (
              <div className="space-y-2">
                <div className="font-semibold text-amber-300">
                  {t.orderJsonHeader} — {getDriveLetter(managedDrive, os)}
                </div>
                <pre className="overflow-x-auto rounded border border-[#1E2937] bg-[#0B1117] p-3.5 text-xs text-cyan-200">
                  {buildVentoyJsonPreview(managedDrive)}
                </pre>
                <div className="pt-2">
                  <OptionRow num={0} label={`← ${t.backOption}`} tone="back" />
                </div>
              </div>
            )}

            {/* INSTALL STEP 1: SELECT DRIVE + REFRESH */}
            {screen === 'install_step1' && (
              <div className="space-y-1">
                <div className="mb-2 font-semibold text-amber-300">{t.step1Header}</div>
                {scannedDrives.length === 0 ? (
                  <div className="py-2 text-amber-300">! {t.noDrivesFound}</div>
                ) : (
                  scannedDrives.map((d, idx) => (
                    <OptionRow key={d.id} num={idx + 1} label={formatDriveLine(d)} />
                  ))
                )}
                <div className="pt-2">
                  <OptionRow num={scannedDrives.length + 1} label={t.refreshList} tone="secondary" />
                </div>
                <div className="pt-1">
                  <OptionRow num={0} label={`← ${t.backOption}`} tone="back" />
                </div>
              </div>
            )}

            {/* INSTALL STEP 2: PARTITION STYLE */}
            {screen === 'install_step2' && (
              <div className="space-y-1">
                <div className="mb-2 font-semibold text-amber-300">{t.step2Header}</div>
                <OptionRow num={1} label="MBR" isDefault />
                <OptionRow num={2} label="GPT" />
                <div className="pt-2">
                  <OptionRow num={0} label={`← ${t.backOption}`} tone="back" />
                </div>
              </div>
            )}

            {/* INSTALL STEP 3: FILESYSTEM */}
            {screen === 'install_step3' && (
              <div className="space-y-1">
                <div className="mb-2 font-semibold text-amber-300">{t.step3Header}</div>
                {availableFs.map((fs, idx) => (
                  <OptionRow key={fs} num={idx + 1} label={fs} isDefault={fs === 'exFAT'} />
                ))}
                <div className="pt-2">
                  <OptionRow num={0} label={`← ${t.backOption}`} tone="back" />
                </div>
              </div>
            )}

            {/* INSTALL STEP 4: CLUSTER SIZE */}
            {screen === 'install_step4' && (
              <div className="space-y-1">
                <div className="mb-2 font-semibold text-amber-300">{t.step4Header}</div>
                <div className="grid grid-cols-1 gap-x-4 sm:grid-cols-2">
                  {CLUSTER_OPTIONS.map((c, idx) => (
                    <OptionRow
                      key={c.key}
                      num={idx + 1}
                      label={lang === 'es' ? c.labelEs : c.labelEn}
                      isDefault={c.key === 'default'}
                    />
                  ))}
                </div>
                <div className="pt-2">
                  <OptionRow num={0} label={`← ${t.backOption}`} tone="back" />
                </div>
              </div>
            )}

            {/* INSTALL STEP 5: RESERVE SPACE Y/N */}
            {screen === 'install_step5' && (
              <div className="space-y-1">
                <div className="mb-2 font-semibold text-amber-300">{t.step5Header}</div>
                <div className="pb-2 text-slate-300">{t.reservePrompt}</div>
                <OptionRow num="N" label={t.no} isDefault onClickValue="n" />
                <OptionRow num="Y" label={t.yes} onClickValue="y" />
                <div className="pt-2">
                  <OptionRow num={0} label={`← ${t.backOption}`} tone="back" />
                </div>
              </div>
            )}

            {/* INSTALL STEP 5 SIZE INPUT */}
            {screen === 'install_step5_size' && (
              <div className="space-y-2">
                <div className="font-semibold text-amber-300">{t.step5Header}</div>
                <div className="text-slate-300">{t.reserveSizePrompt}</div>
                <div className="flex flex-wrap gap-2 pt-1">
                  {['512mb', '1gb', '2gb', '4gb'].map(preset => (
                    <button
                      key={preset}
                      type="button"
                      onClick={() => handleAction(preset)}
                      className="rounded border border-[#243040] bg-[#0F1722] px-2.5 py-1 text-xs text-cyan-300 transition-colors hover:border-cyan-500/60 hover:text-white"
                    >
                      {preset}
                    </button>
                  ))}
                </div>
                <div className="pt-2">
                  <OptionRow num={0} label={`← ${t.backOption}`} tone="back" />
                </div>
              </div>
            )}

            {/* INSTALL STEP 6: ALIGN 4KB */}
            {screen === 'install_step6' && (
              <div className="space-y-1">
                <div className="mb-2 font-semibold text-amber-300">{t.step6Header}</div>
                <div className="pb-2 text-slate-300">{t.alignPrompt}</div>
                <OptionRow num="Y" label={t.yes} isDefault onClickValue="y" />
                <OptionRow num="N" label={t.no} onClickValue="n" />
                <div className="pt-2">
                  <OptionRow num={0} label={`← ${t.backOption}`} tone="back" />
                </div>
              </div>
            )}

            {/* INSTALL STEP 7: SUMMARY */}
            {screen === 'install_step7' && selectedDrive && (
              <div className="space-y-2">
                <div className="font-semibold text-amber-300">{t.step7Header}</div>
                <div className="space-y-1 rounded border border-[#1E2937] bg-[#0B1117] p-3 text-xs sm:text-[13px]">
                  <div><span className="inline-block w-52 text-slate-400">{t.sumDrive}</span>: <span className="text-white">{formatDriveLine(selectedDrive)}</span></div>
                  <div><span className="inline-block w-52 text-slate-400">{t.sumPartition}</span>: <span className="text-cyan-300">{partitionStyle}</span></div>
                  <div><span className="inline-block w-52 text-slate-400">{t.sumFs}</span>: <span className="text-cyan-300">{fileSystem}</span></div>
                  <div><span className="inline-block w-52 text-slate-400">{t.sumCluster}</span>: <span className="text-cyan-300">{selectedClusterLabel}</span></div>
                  <div><span className="inline-block w-52 text-slate-400">{t.sumReserve}</span>: <span className="text-cyan-300">{reservedMb > 0 ? formatMegabytes(reservedMb) : t.reserveNone}</span></div>
                  <div><span className="inline-block w-52 text-slate-400">{t.sumAlign}</span>: <span className="text-cyan-300">{align4Kb ? t.yes : t.no}</span></div>
                </div>
                <div className="pt-1">
                  <OptionRow num={1} label={t.startInstall} tone="accent" />
                  <OptionRow num={0} label={`← ${t.backOption}`} tone="back" />
                </div>
              </div>
            )}

            {/* DOUBLE CONFIRMATION 1 & 2 */}
            {(screen === 'install_confirm1' || screen === 'install_confirm2') && selectedDrive && (
              <div className="space-y-2">
                <div className="font-semibold text-amber-300">{t.step7Header}</div>
                <div className="rounded border border-rose-500/40 bg-rose-950/20 p-3 text-rose-200">
                  ! {screen === 'install_confirm1' ? t.confirm1 : t.confirm2}
                  <div className="mt-1 text-xs text-rose-300">
                    {getDriveLetter(selectedDrive, os)} — {selectedDrive.name} ({selectedDrive.sizeGb} GB)
                  </div>
                </div>
                <OptionRow num="Y" label={t.yes} onClickValue="y" />
                <OptionRow num="N" label={t.no} isDefault onClickValue="n" />
                <div className="pt-1">
                  <OptionRow num={0} label={`← ${t.backOption}`} tone="back" />
                </div>
              </div>
            )}

            {/* RUNNING PROGRESS (Install, Update, or ISO Copy) */}
            {isRunningScreen && (
              <div>
                <div className="font-semibold text-amber-300">
                  {screen === 'install_running'
                    ? `${t.installRunning} ${progress.currentDriveLabel ?? ''}`
                    : screen === 'update_running'
                      ? `${t.updateRunning} ${progress.currentDriveLabel ?? ''}`
                      : `${t.imgAddRunning} ${progress.currentDriveLabel ?? ''}`}
                </div>
                {renderProgressBarBlock()}
              </div>
            )}

            {/* COMPLETED */}
            {(screen === 'install_done' || screen === 'update_done' || screen === 'images_copy_done') && (
              <div className="space-y-3">
                {!doneCancelled && renderProgressBarBlock()}
                <div className={doneCancelled ? 'text-amber-300' : 'font-semibold text-emerald-400'}>
                  {doneCancelled ? `! ${doneMessage}` : `✓ ${doneMessage}`}
                </div>
                <button
                  type="button"
                  onClick={() => handleAction('')}
                  className="rounded border border-[#243040] bg-[#121A24] px-3.5 py-2 text-xs text-slate-100 transition-colors hover:border-cyan-500/50 hover:text-cyan-300"
                >
                  {t.continuePrompt}
                </button>
              </div>
            )}

            {/* PHASE 4: UNATTENDED SELECT DRIVE */}
            {screen === 'unattended_select_drive' && (
              <div className="space-y-1">
                <div className="mb-2 font-semibold text-amber-300">{t.unatSelectHeader}</div>
                {installedScannedDrives.length === 0 ? (
                  <div className="py-2 text-amber-300">! {t.updateNone}</div>
                ) : (
                  <>
                    <div className="pb-1 text-slate-400">{t.imgSelectHint}</div>
                    {installedScannedDrives.map((d, idx) => (
                      <OptionRow
                        key={d.id}
                        num={idx + 1}
                        label={`${formatDriveLine(d)}${d.unattended.length > 0 ? ` · ${d.unattended.length} auto_install` : ''}`}
                      />
                    ))}
                  </>
                )}
                <div className="pt-2">
                  <OptionRow num={installedScannedDrives.length + 1} label={t.refreshList} tone="secondary" />
                </div>
                <div className="pt-1">
                  <OptionRow num={0} label={`← ${t.backOption}`} tone="back" />
                </div>
              </div>
            )}

            {/* PHASE 4: UNATTENDED HUB */}
            {screen === 'unattended_hub' && managedDrive && (
              <div className="space-y-1">
                <div className="mb-2 font-semibold text-amber-300">
                  {t.unatHubHeader} — {getDriveLetter(managedDrive, os)} ({managedDrive.name})
                </div>
                <div className="pb-2 text-xs text-slate-400">
                  {managedDrive.unattended.length} {lang === 'es' ? 'plantillas auto_install activas' : 'active auto_install templates'} · /ventoy/scripts/
                </div>
                <OptionRow num={1} label={t.unatHubList} />
                <OptionRow num={2} label={t.unatHubCreate} tone="accent" />
                <OptionRow num={3} label={t.unatHubRemove} />
                <OptionRow num={4} label={t.imgHubJson} tone="secondary" />
                <div className="pt-2">
                  <OptionRow num={0} label={`← ${t.backOption}`} tone="back" />
                </div>
              </div>
            )}

            {/* PHASE 4: LIST UNATTENDED ASSIGNMENTS */}
            {screen === 'unattended_list' && managedDrive && (
              <div className="space-y-3">
                <div className="font-semibold text-amber-300">
                  {t.unatHubHeader} — {getDriveLetter(managedDrive, os)}
                </div>
                {managedDrive.unattended.length === 0 ? (
                  <div className="py-2 text-amber-300">! {t.unatEmpty}</div>
                ) : (
                  <div className="space-y-1">
                    {managedDrive.unattended.map((u, idx) => (
                      <OptionRow
                        key={u.imagePath}
                        num={idx + 1}
                        label={`${u.imagePath} → ${u.scriptPath} (${u.computerName}, ${u.username}, ${u.locale})`}
                      />
                    ))}
                  </div>
                )}
                {unatPreviewScript && (
                  <pre className="max-h-60 overflow-auto rounded border border-[#1E2937] bg-[#0B1117] p-3 text-xs text-cyan-200">
                    {unatPreviewScript}
                  </pre>
                )}
                <div className="pt-1">
                  <OptionRow num={0} label={`← ${t.backOption}`} tone="back" />
                </div>
              </div>
            )}

            {/* PHASE 4: PICK ISO */}
            {screen === 'unattended_pick_iso' && managedDrive && (
              <div className="space-y-1">
                <div className="mb-2 font-semibold text-amber-300">{t.unatHubHeader}</div>
                {managedDrive.images.length === 0 ? (
                  <div className="py-2 text-amber-300">! {t.imgListEmpty}</div>
                ) : (
                  <>
                    <div className="pb-1 text-slate-400">{t.unatPickIso}</div>
                    {managedDrive.images.map((img, idx) => (
                      <OptionRow
                        key={img.relativePath}
                        num={idx + 1}
                        label={`${img.relativePath} (${formatImageSizeMb(img.sizeMb)})`}
                      />
                    ))}
                  </>
                )}
                <div className="pt-2">
                  <OptionRow num={0} label={`← ${t.backOption}`} tone="back" />
                </div>
              </div>
            )}

            {/* PHASE 4: PICK OS FAMILY */}
            {screen === 'unattended_pick_os' && (
              <div className="space-y-1">
                <div className="mb-2 font-semibold text-amber-300">{t.unatHubHeader} — {unatIsoPath}</div>
                <div className="pb-1 text-slate-400">{t.unatPickOs}</div>
                <OptionRow num={1} label={UNATTENDED_OS_LABELS.win11} isDefault />
                <OptionRow num={2} label={UNATTENDED_OS_LABELS.win10} />
                <OptionRow num={3} label={UNATTENDED_OS_LABELS.ubuntu} />
                <OptionRow num={4} label={UNATTENDED_OS_LABELS.debian} />
                <OptionRow num={5} label={UNATTENDED_OS_LABELS.fedora} />
                <div className="pt-2">
                  <OptionRow num={0} label={`← ${t.backOption}`} tone="back" />
                </div>
              </div>
            )}

            {/* PHASE 4: PROFILE STEP PROMPTS */}
            {(screen === 'unattended_host' ||
              screen === 'unattended_user' ||
              screen === 'unattended_pass' ||
              screen === 'unattended_locale' ||
              screen === 'unattended_kb' ||
              screen === 'unattended_extra') && (
              <div className="space-y-2">
                <div className="font-semibold text-amber-300">
                  {t.unatHubHeader} — {unatIsoPath} ({UNATTENDED_OS_LABELS[unatOsFamily]})
                </div>
                <div className="text-slate-300">{getPromptLabel()}</div>
                {screen === 'unattended_extra' ? (
                  <div className="space-y-1">
                    <OptionRow num="Y" label={t.yes} isDefault onClickValue="y" />
                    <OptionRow num="N" label={t.no} onClickValue="n" />
                  </div>
                ) : (
                  <button
                    type="button"
                    onClick={() => handleAction('')}
                    className="rounded border border-[#243040] bg-[#0F1722] px-3 py-1 text-xs text-cyan-300 hover:border-cyan-500/60 hover:text-white"
                  >
                    {lang === 'es' ? 'Usar valor por defecto (Enter)' : 'Use default value (Enter)'}
                  </button>
                )}
                <div className="pt-2">
                  <OptionRow num={0} label={`← ${t.backOption}`} tone="back" />
                </div>
              </div>
            )}

            {/* PHASE 4: REMOVE ASSIGNMENT */}
            {screen === 'unattended_remove' && managedDrive && (
              <div className="space-y-1">
                <div className="mb-2 font-semibold text-amber-300">{t.unatHubRemove}</div>
                {managedDrive.unattended.length === 0 ? (
                  <div className="py-2 text-amber-300">! {t.unatEmpty}</div>
                ) : (
                  managedDrive.unattended.map((u, idx) => (
                    <OptionRow key={u.imagePath} num={idx + 1} label={`${u.imagePath} → ${u.scriptPath}`} />
                  ))
                )}
                <div className="pt-2">
                  <OptionRow num={0} label={`← ${t.backOption}`} tone="back" />
                </div>
              </div>
            )}

            {/* PHASE 4: VENTOY.JSON PREVIEW */}
            {screen === 'unattended_json' && managedDrive && (
              <div className="space-y-2">
                <div className="font-semibold text-amber-300">
                  {t.orderJsonHeader} — {getDriveLetter(managedDrive, os)}
                </div>
                <pre className="max-h-72 overflow-auto rounded border border-[#1E2937] bg-[#0B1117] p-3 text-xs text-cyan-200">
                  {buildVentoyJsonPreview(managedDrive)}
                </pre>
                <div className="pt-1">
                  <OptionRow num={0} label={`← ${t.backOption}`} tone="back" />
                </div>
              </div>
            )}
          </div>
        )}
      </div>

      {/* Live Keyboard Prompt Footer */}
      {screen !== 'exited' && !isRunningScreen && (
        <form
          onSubmit={e => {
            e.preventDefault();
            handleAction(inputVal);
          }}
          className="flex items-center gap-2 border-t border-[#1E2937] bg-[#0B1117] px-4 py-3 font-mono text-xs sm:text-[13px]"
        >
          <span className="shrink-0 text-cyan-400">&gt;</span>
          <span className="hidden shrink-0 text-slate-400 sm:inline">{getPromptLabel()}:</span>
          <input
            ref={inputRef}
            type="text"
            value={inputVal}
            onChange={e => setInputVal(e.target.value)}
            placeholder={
              screen === 'install_step5_size'
                ? '1gb / 512mb'
                : screen === 'images_add_path'
                  ? os === 'windows'
                    ? '1..6 o C:\\ISOs\\archivo.iso'
                    : '1..6 o /home/user/ISOs/archivo.iso'
                  : lang === 'es'
                    ? 'Escribe una opción y pulsa Enter...'
                    : 'Type option and press Enter...'
            }
            className="w-full bg-transparent text-white placeholder-slate-600 focus:outline-none"
          />
          <button
            type="submit"
            className="shrink-0 rounded bg-[#182330] px-3 py-1.5 font-sans text-xs font-medium text-slate-200 transition-colors hover:bg-cyan-500 hover:text-slate-950"
          >
            Enter
          </button>
        </form>
      )}
    </div>
  );
};
