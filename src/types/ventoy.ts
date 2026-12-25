export type HostOs = 'windows' | 'linux';
export type AppLang = 'es' | 'en';
export type PartitionStyle = 'MBR' | 'GPT';
export type FileSystemType = 'exFAT' | 'NTFS' | 'FAT32' | 'UDF' | 'ext4' | 'ext3' | 'ext2' | 'Btrfs' | 'XFS';
export type VentoyMenuMode = 'list' | 'tree';

export interface ClusterOption {
  key: string;
  labelEs: string;
  labelEn: string;
  bytes: number | null;
}

export const CLUSTER_OPTIONS: ClusterOption[] = [
  { key: 'default', labelEs: 'Por defecto', labelEn: 'Default', bytes: null },
  { key: '2kb', labelEs: '2 KB', labelEn: '2 KB', bytes: 2 * 1024 },
  { key: '4kb', labelEs: '4 KB', labelEn: '4 KB', bytes: 4 * 1024 },
  { key: '8kb', labelEs: '8 KB', labelEn: '8 KB', bytes: 8 * 1024 },
  { key: '16kb', labelEs: '16 KB', labelEn: '16 KB', bytes: 16 * 1024 },
  { key: '32kb', labelEs: '32 KB', labelEn: '32 KB', bytes: 32 * 1024 },
  { key: '64kb', labelEs: '64 KB', labelEn: '64 KB', bytes: 64 * 1024 },
  { key: '128kb', labelEs: '128 KB', labelEn: '128 KB', bytes: 128 * 1024 },
  { key: '256kb', labelEs: '256 KB', labelEn: '256 KB', bytes: 256 * 1024 },
  { key: '512kb', labelEs: '512 KB', labelEn: '512 KB', bytes: 512 * 1024 },
  { key: '1mb', labelEs: '1 MB', labelEn: '1 MB', bytes: 1024 * 1024 },
  { key: '2mb', labelEs: '2 MB', labelEn: '2 MB', bytes: 2 * 1024 * 1024 },
  { key: '4mb', labelEs: '4 MB', labelEn: '4 MB', bytes: 4 * 1024 * 1024 },
  { key: '8mb', labelEs: '8 MB', labelEn: '8 MB', bytes: 8 * 1024 * 1024 },
  { key: '16mb', labelEs: '16 MB', labelEn: '16 MB', bytes: 16 * 1024 * 1024 },
  { key: '32mb', labelEs: '32 MB', labelEn: '32 MB', bytes: 32 * 1024 * 1024 }
];

export const SUPPORTED_IMAGE_EXTENSIONS = ['.iso', '.wim', '.img', '.vhd', '.vhdx', '.efi'] as const;

export interface BootImageItem {
  relativePath: string;
  fileName: string;
  sizeMb: number;
  alias?: string;
}

export interface VentoyMenuConfig {
  defaultImage: string | null;
  timeoutSec: number;
  menuMode: VentoyMenuMode;
}

export type UnattendedOsFamily = 'win11' | 'win10' | 'ubuntu' | 'debian' | 'fedora';

export interface UnattendedConfig {
  imagePath: string;
  osFamily: UnattendedOsFamily;
  scriptPath: string;
  computerName: string;
  username: string;
  password: string;
  locale: string;
  keyboard: string;
  productKey?: string;
  bypassWin11: boolean;
  enableSsh: boolean;
  timeoutSec: number;
  scriptContent: string;
}

/** Random password for the demo's templates; it never falls back to a fixed one. */
export function generateUnattendedPassword(): string {
  const alphabet = 'ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789';
  const limit = 256 - (256 % alphabet.length);
  let result = '';
  while (result.length < 20) {
    const [byte] = crypto.getRandomValues(new Uint8Array(1));
    if (byte < limit) result += alphabet[byte % alphabet.length];
  }
  return result;
}

export const UNATTENDED_OS_LABELS: Record<UnattendedOsFamily, string> = {
  win11: 'Windows 11 (autounattend.xml)',
  win10: 'Windows 10 (autounattend.xml)',
  ubuntu: 'Ubuntu Autoinstall (cloud-init user-data)',
  debian: 'Debian Preseed (preseed.cfg)',
  fedora: 'Fedora / RHEL Kickstart (ks.cfg)'
};

export interface SampleLocalImage {
  fileName: string;
  winPath: string;
  linuxPath: string;
  sizeMb: number;
  suggestedAlias: string;
}

export const SAMPLE_LOCAL_IMAGES: SampleLocalImage[] = [
  {
    fileName: 'Windows11_24H2_Spanish_x64.iso',
    winPath: 'C:\\ISOs\\Windows11_24H2_Spanish_x64.iso',
    linuxPath: '/home/user/ISOs/Windows11_24H2_Spanish_x64.iso',
    sizeMb: 5540,
    suggestedAlias: 'Windows 11 24H2 (ES)'
  },
  {
    fileName: 'ubuntu-24.04.2-desktop-amd64.iso',
    winPath: 'C:\\ISOs\\ubuntu-24.04.2-desktop-amd64.iso',
    linuxPath: '/home/user/ISOs/ubuntu-24.04.2-desktop-amd64.iso',
    sizeMb: 6042,
    suggestedAlias: 'Ubuntu 24.04.2 LTS'
  },
  {
    fileName: 'debian-12.9.0-amd64-netinst.iso',
    winPath: 'C:\\ISOs\\debian-12.9.0-amd64-netinst.iso',
    linuxPath: '/home/user/ISOs/debian-12.9.0-amd64-netinst.iso',
    sizeMb: 648,
    suggestedAlias: 'Debian 12 Netinst'
  },
  {
    fileName: 'clonezilla-live-3.2.0-amd64.iso',
    winPath: 'C:\\ISOs\\clonezilla-live-3.2.0-amd64.iso',
    linuxPath: '/home/user/ISOs/clonezilla-live-3.2.0-amd64.iso',
    sizeMb: 412,
    suggestedAlias: 'Clonezilla Live'
  },
  {
    fileName: 'HBCD_PE_x64.iso',
    winPath: 'C:\\ISOs\\HBCD_PE_x64.iso',
    linuxPath: '/home/user/ISOs/HBCD_PE_x64.iso',
    sizeMb: 3120,
    suggestedAlias: "Hiren's BootCD PE"
  },
  {
    fileName: 'WinPE_Rescue_x64.wim',
    winPath: 'C:\\ISOs\\WinPE_Rescue_x64.wim',
    linuxPath: '/home/user/ISOs/WinPE_Rescue_x64.wim',
    sizeMb: 485,
    suggestedAlias: 'WinPE Rescue Tools'
  }
];

export interface SimulatedUsbDrive {
  id: string;
  winLetter: string;
  winPhyDrive: number;
  linuxPath: string;
  name: string;
  sizeGb: number;
  isVentoyInstalled: boolean;
  ventoyVersion: string | null;
  partitionStyle?: PartitionStyle;
  fileSystem?: FileSystemType;
  images: BootImageItem[];
  menuConfig: VentoyMenuConfig;
  unattended: UnattendedConfig[];
}

export interface InstallConfig {
  driveId: string;
  partitionStyle: PartitionStyle;
  fileSystem: FileSystemType;
  clusterKey: string;
  reservedSpaceMb: number;
  align4Kb: boolean;
}

export function getDriveLetter(drive: SimulatedUsbDrive, os: HostOs): string {
  return os === 'windows' ? drive.winLetter : drive.linuxPath;
}

export function getAvailableFileSystems(os: HostOs): FileSystemType[] {
  if (os === 'windows') {
    return ['exFAT', 'NTFS', 'FAT32', 'UDF'];
  }
  return ['exFAT', 'NTFS', 'FAT32', 'UDF', 'ext4', 'ext3', 'ext2', 'Btrfs', 'XFS'];
}

export function isSupportedImageFile(filePath: string): boolean {
  const clean = filePath.trim().replace(/^["']|["']$/g, '').toLowerCase();
  return SUPPORTED_IMAGE_EXTENSIONS.some(ext => clean.endsWith(ext));
}

export function normalizeVentoyPath(rawPath: string): string {
  let clean = rawPath.trim().replace(/\\/g, '/').replace(/\/+/g, '/');
  if (!clean.startsWith('/')) clean = '/' + clean;
  return clean;
}

export function extractFileName(rawPath: string): string {
  const clean = rawPath.trim().replace(/^["']|["']$/g, '').replace(/\\/g, '/');
  const parts = clean.split('/').filter(Boolean);
  return parts[parts.length - 1] ?? clean;
}

export function formatImageSizeMb(sizeMb: number): string {
  if (sizeMb >= 1024) {
    return `${(sizeMb / 1024).toFixed(2)} GB`;
  }
  return `${Math.round(sizeMb)} MB`;
}

export function buildVentoyJsonPreview(drive: SimulatedUsbDrive): string {
  const control: Record<string, string>[] = [
    { VTOY_DEFAULT_MENU_MODE: drive.menuConfig.menuMode === 'tree' ? '1' : '0' }
  ];
  if (drive.menuConfig.defaultImage) {
    control.push({ VTOY_DEFAULT_IMAGE: normalizeVentoyPath(drive.menuConfig.defaultImage) });
  }
  if (drive.menuConfig.timeoutSec > 0) {
    control.push({ VTOY_MENU_TIMEOUT: String(drive.menuConfig.timeoutSec) });
  }

  const root: Record<string, unknown> = { control };

  if (drive.images.length > 0) {
    root.image_list = drive.images.map(img => normalizeVentoyPath(img.relativePath));
  }

  const aliases = drive.images
    .filter(img => img.alias && img.alias.trim().length > 0)
    .map(img => ({
      image: normalizeVentoyPath(img.relativePath),
      alias: img.alias!.trim()
    }));

  if (aliases.length > 0) {
    root.menu_alias = aliases;
  }

  if (drive.unattended.length > 0) {
    root.auto_install = drive.unattended.map(u => ({
      image: normalizeVentoyPath(u.imagePath),
      template: [normalizeVentoyPath(u.scriptPath)],
      autosel: 1,
      timeout: u.timeoutSec
    }));
  }

  return JSON.stringify(root, null, 2);
}

export function buildUnattendedScriptPath(imagePath: string, osFamily: UnattendedOsFamily): string {
  const fileName = extractFileName(imagePath).replace(/\.[^.]+$/, '');
  const slug = fileName.toLowerCase().replace(/[^a-z0-9]+/g, '_').replace(/^_+|_+$/g, '') || 'os';
  switch (osFamily) {
    case 'win11':
      return `/ventoy/scripts/${slug}_win11_autounattend.xml`;
    case 'win10':
      return `/ventoy/scripts/${slug}_win10_autounattend.xml`;
    case 'ubuntu':
      return `/ventoy/scripts/${slug}_ubuntu_user-data.yaml`;
    case 'debian':
      return `/ventoy/scripts/${slug}_debian_preseed.cfg`;
    case 'fedora':
      return `/ventoy/scripts/${slug}_fedora_ks.cfg`;
  }
}

function escapeXml(value: string): string {
  return value
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&apos;');
}

export function generateUnattendedScript(
  cfg: Omit<UnattendedConfig, 'scriptPath' | 'scriptContent'>
): string {
  if (cfg.osFamily === 'win11' || cfg.osFamily === 'win10') {
    const bypassBlock =
      cfg.osFamily === 'win11' && cfg.bypassWin11
        ? `      <RunSynchronous>
        <RunSynchronousCommand wcm:action="add">
          <Order>1</Order>
          <Path>reg add HKLM\\SYSTEM\\Setup\\LabConfig /v BypassTPMCheck /t REG_DWORD /d 1 /f</Path>
        </RunSynchronousCommand>
        <RunSynchronousCommand wcm:action="add">
          <Order>2</Order>
          <Path>reg add HKLM\\SYSTEM\\Setup\\LabConfig /v BypassSecureBootCheck /t REG_DWORD /d 1 /f</Path>
        </RunSynchronousCommand>
        <RunSynchronousCommand wcm:action="add">
          <Order>3</Order>
          <Path>reg add HKLM\\SYSTEM\\Setup\\LabConfig /v BypassRAMCheck /t REG_DWORD /d 1 /f</Path>
        </RunSynchronousCommand>
      </RunSynchronous>\n`
        : '';

    const keyBlock = cfg.productKey?.trim()
      ? `        <ProductKey><Key>${escapeXml(cfg.productKey.trim())}</Key><WillShowUI>OnError</WillShowUI></ProductKey>\n`
      : '        <ProductKey><WillShowUI>Never</WillShowUI></ProductKey>\n';

    return `<?xml version="1.0" encoding="utf-8"?>
<!-- Generated by Ventoy 2026 by CroketWorld (https://croket.tech) -->
<unattend xmlns="urn:schemas-microsoft-com:unattend" xmlns:wcm="http://schemas.microsoft.com/WMIConfig/2002/State">
  <settings pass="windowsPE">
    <component name="Microsoft-Windows-International-Core-WinPE" processorArchitecture="amd64" publicKeyToken="31bf3856ad364e35" language="neutral" versionScope="nonSxS">
      <SetupUILanguage><UILanguage>${escapeXml(cfg.locale)}</UILanguage></SetupUILanguage>
      <InputLocale>${escapeXml(cfg.locale)}</InputLocale>
      <SystemLocale>${escapeXml(cfg.locale)}</SystemLocale>
      <UILanguage>${escapeXml(cfg.locale)}</UILanguage>
      <UserLocale>${escapeXml(cfg.locale)}</UserLocale>
    </component>
    <component name="Microsoft-Windows-Setup" processorArchitecture="amd64" publicKeyToken="31bf3856ad364e35" language="neutral" versionScope="nonSxS">
${bypassBlock}      <UserData>
${keyBlock}        <AcceptEula>true</AcceptEula>
      </UserData>
    </component>
  </settings>
  <settings pass="specialize">
    <component name="Microsoft-Windows-Shell-Setup" processorArchitecture="amd64" publicKeyToken="31bf3856ad364e35" language="neutral" versionScope="nonSxS">
      <ComputerName>${escapeXml(cfg.computerName)}</ComputerName>
      <TimeZone>Romance Standard Time</TimeZone>
    </component>
  </settings>
  <settings pass="oobeSystem">
    <component name="Microsoft-Windows-Shell-Setup" processorArchitecture="amd64" publicKeyToken="31bf3856ad364e35" language="neutral" versionScope="nonSxS">
      <OOBE>
        <HideEULAPage>true</HideEULAPage>
        <HideOnlineAccountScreens>true</HideOnlineAccountScreens>
        <HideWirelessSetupInOOBE>true</HideWirelessSetupInOOBE>
        <ProtectYourPC>3</ProtectYourPC>
      </OOBE>
      <UserAccounts>
        <LocalAccounts>
          <LocalAccount wcm:action="add">
            <Name>${escapeXml(cfg.username)}</Name>
            <Group>Administrators</Group>
            <Password><Value>${escapeXml(cfg.password)}</Value><PlainText>true</PlainText></Password>
          </LocalAccount>
        </LocalAccounts>
      </UserAccounts>
    </component>
  </settings>
</unattend>`;
  }

  if (cfg.osFamily === 'ubuntu') {
    return `#cloud-config
# Generated by Ventoy 2026 by CroketWorld (https://croket.tech)
autoinstall:
  version: 1
  locale: ${cfg.locale.replace('-', '_')}.UTF-8
  keyboard:
    layout: ${cfg.keyboard}
  identity:
    hostname: ${cfg.computerName}
    username: ${cfg.username}
    password: "$6$ventoy2026$replace-with-mkpasswd-hash"
  ssh:
    install-server: ${cfg.enableSsh ? 'true' : 'false'}
    allow-pw: ${cfg.enableSsh ? 'true' : 'false'}
  storage:
    layout:
      name: lvm
  packages:
    - curl
    - net-tools
  late-commands:
    - echo "Provisioned by Ventoy 2026 by CroketWorld" > /target/etc/ventoy2026-release`;
  }

  if (cfg.osFamily === 'debian') {
    return `# Debian Preseed — Generated by Ventoy 2026 by CroketWorld (https://croket.tech)
d-i debian-installer/locale string ${cfg.locale.replace('-', '_')}.UTF-8
d-i keyboard-configuration/xkb-keymap select ${cfg.keyboard}
d-i netcfg/get_hostname string ${cfg.computerName}
d-i passwd/root-login boolean false
d-i passwd/user-fullname string ${cfg.username}
d-i passwd/username string ${cfg.username}
d-i passwd/user-password password ${cfg.password}
d-i passwd/user-password-again password ${cfg.password}
d-i partman-auto/method string regular
d-i partman-auto/choose_recipe select atomic
d-i partman/confirm_nooverwrite boolean true
tasksel tasksel/first multiselect standard${cfg.enableSsh ? ', ssh-server' : ''}
d-i finish-install/reboot_in_progress note`;
  }

  return `# Fedora / RHEL Kickstart — Generated by Ventoy 2026 by CroketWorld (https://croket.tech)
lang ${cfg.locale.replace('-', '_')}.UTF-8
keyboard --xlayouts='${cfg.keyboard}'
network --bootproto=dhcp --hostname=${cfg.computerName}
rootpw --lock
user --groups=wheel --name=${cfg.username} --password=${cfg.password} --plaintext
clearpart --all --initlabel
autopart --type=lvm
${cfg.enableSsh ? 'services --enabled=sshd' : 'services --disabled=sshd'}
reboot

%packages
@^minimal-environment
${cfg.enableSsh ? 'openssh-server' : ''}
%end`;
}

export function parseReservedSpaceToMb(raw: string): number | null {
  const match = raw.trim().match(/^(\d+(?:[.,]\d+)?)\s*(gb|mb|g|m)$/i);
  if (!match) return null;
  const val = parseFloat(match[1].replace(',', '.'));
  if (!Number.isFinite(val) || val <= 0) return null;
  const unit = match[2].toLowerCase();
  const mb = unit === 'gb' || unit === 'g' ? val * 1024 : val;
  if (mb < 1) return null;
  return Math.round(mb);
}

export function formatMegabytes(mb: number): string {
  if (mb <= 0) return '0 MB';
  if (mb >= 1024 && mb % 1024 === 0) return `${mb / 1024} GB`;
  return mb >= 1024 ? `${(mb / 1024).toFixed(2)} GB (${mb} MB)` : `${mb} MB`;
}

export function buildNativeBackendCommand(drive: SimulatedUsbDrive, cfg: InstallConfig, os: HostOs): string {
  if (os === 'windows') {
    const parts = ['Ventoy2Disk.exe', 'VTOYCLI', '/I', `/PhyDrive:${drive.winPhyDrive}`];
    if (cfg.partitionStyle === 'GPT') parts.push('/GPT');
    if (cfg.reservedSpaceMb > 0) parts.push(`/R:${cfg.reservedSpaceMb}`);
    if (!cfg.align4Kb) parts.push('/No4K');
    parts.push(`/FS:${cfg.fileSystem.toUpperCase()}`);
    const cluster = CLUSTER_OPTIONS.find(c => c.key === cfg.clusterKey);
    if (cluster?.bytes) parts.push(`/ClusterSize:${cluster.bytes}`);
    return parts.join(' ');
  }
  const parts = ['sh', 'INSTALL/Ventoy2Disk.sh', '-I'];
  if (cfg.partitionStyle === 'GPT') parts.push('-g');
  if (cfg.reservedSpaceMb > 0) parts.push(`-r ${cfg.reservedSpaceMb}`);
  parts.push('-s', drive.linuxPath);
  let cmd = parts.join(' ');
  if (cfg.fileSystem !== 'exFAT' || cfg.clusterKey !== 'default') {
    const mkfs =
      cfg.fileSystem === 'exFAT' ? 'mkfs.exfat' :
      cfg.fileSystem === 'NTFS' ? 'mkfs.ntfs -Q' :
      cfg.fileSystem === 'FAT32' ? 'mkfs.vfat -F 32' :
      cfg.fileSystem === 'UDF' ? 'mkudffs' :
      `mkfs.${cfg.fileSystem.toLowerCase()} -F`;
    cmd += ` && ${mkfs} ${drive.linuxPath}1`;
  }
  return cmd;
}

export function buildNativeUpdateCommand(drive: SimulatedUsbDrive, os: HostOs): string {
  if (os === 'windows') {
    return `Ventoy2Disk.exe VTOYCLI /U /PhyDrive:${drive.winPhyDrive}`;
  }
  return `sh INSTALL/Ventoy2Disk.sh -u ${drive.linuxPath}`;
}
