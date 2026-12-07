export type CatalogCategory = 'Windows' | 'LinuxDesktop' | 'LinuxServer' | 'RescueIT' | 'CroketWorld';

export interface OfficialIsoCatalogItem {
  id: string;
  name: string;
  version: string;
  category: CatalogCategory;
  arch: string;
  fileName: string;
  officialUrl: string;
  sha256: string;
  sizeMb: number;
  suggestedAlias: string;
  defaultFolder: string;
  descriptionEs: string;
  descriptionEn: string;
  isBundledCroket?: boolean;
}

export const OFFICIAL_ISO_CATALOG: OfficialIsoCatalogItem[] = [
  {
    id: 'croket-it-repair-2026',
    name: 'CroketWorld IT Repair & Maintenance 2026',
    version: '2026.1',
    category: 'CroketWorld',
    arch: 'x86_64',
    fileName: 'CroketWorld-IT-Repair-2026.iso',
    officialUrl: 'https://releases.croket.tech/isos/CroketWorld-IT-Repair-2026.iso',
    sha256: 'e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855',
    sizeMb: 780,
    suggestedAlias: 'CroketWorld IT Repair & Maintenance 2026',
    defaultFolder: 'ISO',
    descriptionEs: 'ISO de serie de reparación, diagnóstico SMART/NVMe, rescate de particiones, arranque Windows/UEFI y utilidades de red IT.',
    descriptionEn: 'Default IT repair, SMART/NVMe diagnostics, partition recovery, Windows/UEFI boot rescue & network utilities ISO.',
    isBundledCroket: true
  },
  {
    id: 'croket-support-2026',
    name: 'CroketWorld Boot Support Agent (.NET 11)',
    version: '2026.1',
    category: 'CroketWorld',
    arch: 'x86_64',
    fileName: 'croket-support.iso',
    officialUrl: 'https://releases.croket.tech/isos/croket-support.iso',
    sha256: '9f86d081884c7d659a2feaa0c55ad015a3bf4f1b2b0b822cd15d6c15b0f00a08',
    sizeMb: 118,
    suggestedAlias: 'Soporte CroketWorld (support.croket.tech)',
    defaultFolder: 'ventoy',
    descriptionEs: 'ISO ligera con consola .NET 11 y drivers Ethernet genéricos para reportar fallos a support.croket.tech desde F8.',
    descriptionEn: 'Lightweight bootable .NET 11 console with generic Ethernet drivers to submit bug reports to support.croket.tech via F8.',
    isBundledCroket: true
  },
  {
    id: 'windows-11-24h2-es',
    name: 'Windows 11 24H2 (Microsoft Official)',
    version: '24H2',
    category: 'Windows',
    arch: 'x64',
    fileName: 'Win11_24H2_Spanish_x64.iso',
    officialUrl: 'https://www.microsoft.com/software-download/windows11',
    sha256: 'f48554959c03904c2459835763a0214c995271535129273198237451982374aa',
    sizeMb: 5540,
    suggestedAlias: 'Windows 11 24H2 (Oficial)',
    defaultFolder: '',
    descriptionEs: 'Imagen oficial Windows 11 24H2 compatible con autounattend.xml y bypass LabConfig.',
    descriptionEn: 'Official Windows 11 24H2 image compatible with autounattend.xml and LabConfig bypass.'
  },
  {
    id: 'ubuntu-24.04-desktop',
    name: 'Ubuntu 24.04.2 LTS Desktop',
    version: '24.04.2 LTS',
    category: 'LinuxDesktop',
    arch: 'amd64',
    fileName: 'ubuntu-24.04.2-desktop-amd64.iso',
    officialUrl: 'https://releases.ubuntu.com/24.04.2/ubuntu-24.04.2-desktop-amd64.iso',
    sha256: 'd6dab0c3a657988501b4bd76f1297c053df710e06e0c3ae1601226683df2b24b',
    sizeMb: 6042,
    suggestedAlias: 'Ubuntu 24.04.2 LTS Desktop',
    defaultFolder: 'ISO',
    descriptionEs: 'Imagen oficial de Canonical Ubuntu LTS Desktop.',
    descriptionEn: 'Official Canonical Ubuntu LTS Desktop release.'
  },
  {
    id: 'ubuntu-24.04-server',
    name: 'Ubuntu 24.04.2 LTS Live Server',
    version: '24.04.2 LTS',
    category: 'LinuxServer',
    arch: 'amd64',
    fileName: 'ubuntu-24.04.2-live-server-amd64.iso',
    officialUrl: 'https://releases.ubuntu.com/24.04.2/ubuntu-24.04.2-live-server-amd64.iso',
    sha256: 'd6dab0c3a657988501b4bd76f1297c053df710e06e0c3ae1601226683df2b24c',
    sizeMb: 2680,
    suggestedAlias: 'Ubuntu 24.04.2 LTS Server',
    defaultFolder: 'ISO',
    descriptionEs: 'Instalador oficial Ubuntu Server con soporte cloud-init autoinstall.',
    descriptionEn: 'Official Ubuntu Server installer with cloud-init autoinstall support.'
  },
  {
    id: 'debian-12-netinst',
    name: 'Debian 12 Bookworm Netinst',
    version: '12.9.0',
    category: 'LinuxServer',
    arch: 'amd64',
    fileName: 'debian-12.9.0-amd64-netinst.iso',
    officialUrl: 'https://cdimage.debian.org/debian-cd/current/amd64/iso-cd/debian-12.9.0-amd64-netinst.iso',
    sha256: '1257373c706d8c07e6917942736a865dfff557d21d76ea3040bb1039eb72a054',
    sizeMb: 648,
    suggestedAlias: 'Debian 12.9 Bookworm',
    defaultFolder: 'ISO',
    descriptionEs: 'Instalador oficial de red Debian 12 compatible con preseed.cfg.',
    descriptionEn: 'Official Debian 12 network installer compatible with preseed.cfg.'
  },
  {
    id: 'fedora-41-workstation',
    name: 'Fedora 41 Workstation Live',
    version: '41-1.4',
    category: 'LinuxDesktop',
    arch: 'x86_64',
    fileName: 'Fedora-Workstation-Live-x86_64-41-1.4.iso',
    officialUrl: 'https://download.fedoraproject.org/pub/fedora/linux/releases/41/Workstation/x86_64/iso/Fedora-Workstation-Live-x86_64-41-1.4.iso',
    sha256: '4b6637e728b51b849e13895d102a5968a51773789c6f7f9e1586f7c27c694b21',
    sizeMb: 2450,
    suggestedAlias: 'Fedora 41 Workstation',
    defaultFolder: 'ISO',
    descriptionEs: 'Imagen oficial Fedora 41 Live compatible con Kickstart (ks.cfg).',
    descriptionEn: 'Official Fedora 41 Live image with Kickstart (ks.cfg) support.'
  },
  {
    id: 'linuxmint-22-cinnamon',
    name: 'Linux Mint 22.1 Cinnamon',
    version: '22.1 Xia',
    category: 'LinuxDesktop',
    arch: '64bit',
    fileName: 'linuxmint-22.1-cinnamon-64bit.iso',
    officialUrl: 'https://mirrors.edge.kernel.org/linuxmint/stable/22.1/linuxmint-22.1-cinnamon-64bit.iso',
    sha256: 'c541f277c645a659220e01831231214264f72c38f8651071f17f9e73f01189ab',
    sizeMb: 2890,
    suggestedAlias: 'Linux Mint 22.1 Cinnamon',
    defaultFolder: 'ISO',
    descriptionEs: 'Edición oficial Linux Mint LTS con escritorio Cinnamon.',
    descriptionEn: 'Official Linux Mint LTS release with Cinnamon desktop.'
  },
  {
    id: 'archlinux-latest',
    name: 'Arch Linux Rolling ISO',
    version: '2026.01.01',
    category: 'LinuxDesktop',
    arch: 'x86_64',
    fileName: 'archlinux-x86_64.iso',
    officialUrl: 'https://geo.mirror.pkgbuild.com/iso/latest/archlinux-x86_64.iso',
    sha256: '8d24c9b498115f039235052ab5e11c30829fa12c5674ef124f27430df902f40a',
    sizeMb: 1120,
    suggestedAlias: 'Arch Linux Rolling',
    defaultFolder: 'ISO',
    descriptionEs: 'Imagen oficial rolling release de Arch Linux.',
    descriptionEn: 'Official Arch Linux rolling release image.'
  },
  {
    id: 'clonezilla-live-3.2',
    name: 'Clonezilla Live',
    version: '3.2.0-5',
    category: 'RescueIT',
    arch: 'amd64',
    fileName: 'clonezilla-live-3.2.0-5-amd64.iso',
    officialUrl: 'https://downloads.sourceforge.net/project/clonezilla/clonezilla_live_stable/3.2.0-5/clonezilla-live-3.2.0-5-amd64.iso',
    sha256: '7f42a69c18a39187344f9b078671235f8a22f3c86182c42f1289b37a0b6c29d1',
    sizeMb: 412,
    suggestedAlias: 'Clonezilla Live 3.2',
    defaultFolder: 'ISO',
    descriptionEs: 'Herramienta oficial de clonación de discos y backup bare-metal.',
    descriptionEn: 'Official disk imaging, cloning and bare-metal backup live ISO.'
  },
  {
    id: 'systemrescue-11',
    name: 'SystemRescue',
    version: '11.03',
    category: 'RescueIT',
    arch: 'amd64',
    fileName: 'systemrescue-11.03-amd64.iso',
    officialUrl: 'https://fastly-cdn.system-rescue.org/releases/11.03/systemrescue-11.03-amd64.iso',
    sha256: '9b1a5c7e83f0192b103f7a440f012388673e211a8431234a54670a1b8c9d0e1f',
    sizeMb: 920,
    suggestedAlias: 'SystemRescue 11.03',
    defaultFolder: 'ISO',
    descriptionEs: 'Entorno live oficial de rescate de sistemas y recuperación de datos.',
    descriptionEn: 'Official live system rescue and data recovery environment.'
  }
];

export interface ExternalTranslationPackInfo {
  localeCode: string;
  displayName: string;
  format: 'BuiltIn' | 'json' | 'crkwtranslation';
  author: string;
  fallbackLang: 'es' | 'en';
  keyCount: number;
  previewOverrides: {
    mainHeader: string;
    install: string;
    update: string;
    catalog: string;
  };
}

export const BUILTIN_AND_SAMPLE_TRANSLATION_PACKS: ExternalTranslationPackInfo[] = [
  {
    localeCode: 'es-ES',
    displayName: 'Español (España)',
    format: 'BuiltIn',
    author: 'CroketWorld',
    fallbackLang: 'es',
    keyCount: 118,
    previewOverrides: {
      mainHeader: 'MENÚ PRINCIPAL',
      install: 'Instalar',
      update: 'Actualizar',
      catalog: 'Descargar ISOs oficiales'
    }
  },
  {
    localeCode: 'en-GB',
    displayName: 'English (UK)',
    format: 'BuiltIn',
    author: 'CroketWorld',
    fallbackLang: 'en',
    keyCount: 118,
    previewOverrides: {
      mainHeader: 'MAIN MENU',
      install: 'Install',
      update: 'Update',
      catalog: 'Download Official ISOs'
    }
  },
  {
    localeCode: 'fr-FR',
    displayName: 'Français (France)',
    format: 'json',
    author: 'CroketWorld Community',
    fallbackLang: 'en',
    keyCount: 17,
    previewOverrides: {
      mainHeader: 'MENU PRINCIPAL',
      install: 'Installer',
      update: 'Mettre à jour',
      catalog: 'Télécharger des ISOs officielles'
    }
  },
  {
    localeCode: 'pt-BR',
    displayName: 'Português (Brasil)',
    format: 'crkwtranslation',
    author: 'CroketWorld Community',
    fallbackLang: 'es',
    keyCount: 17,
    previewOverrides: {
      mainHeader: 'MENU PRINCIPAL',
      install: 'Instalar',
      update: 'Atualizar',
      catalog: 'Baixar ISOs oficiais'
    }
  },
  {
    localeCode: 'de-DE',
    displayName: 'Deutsch (Deutschland)',
    format: 'crkwtranslation',
    author: 'CroketWorld Community',
    fallbackLang: 'en',
    keyCount: 17,
    previewOverrides: {
      mainHeader: 'HAUPTMENÜ',
      install: 'Installieren',
      update: 'Aktualisieren',
      catalog: 'Offizielle ISOs herunterladen'
    }
  }
];
