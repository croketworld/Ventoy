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
    id: 'ubuntu-24.04-desktop',
    name: 'Ubuntu 24.04.5 LTS Desktop',
    version: '24.04.5.1 LTS',
    category: 'LinuxDesktop',
    arch: 'amd64',
    fileName: 'ubuntu-24.04.5.1-desktop-amd64.iso',
    officialUrl: 'https://releases.ubuntu.com/24.04/ubuntu-24.04.5.1-desktop-amd64.iso',
    sha256: '4da4a0c9035da8e68a59a838674f403f0a54472c78a83b4fb7f78d03588f85a7',
    sizeMb: 5961,
    suggestedAlias: 'Ubuntu 24.04.5 LTS Desktop',
    defaultFolder: 'ISO',
    descriptionEs: 'Imagen oficial de Canonical Ubuntu LTS Desktop.',
    descriptionEn: 'Official Canonical Ubuntu LTS Desktop release.'
  },
  {
    id: 'ubuntu-24.04-server',
    name: 'Ubuntu 24.04.5 LTS Live Server',
    version: '24.04.5 LTS',
    category: 'LinuxServer',
    arch: 'amd64',
    fileName: 'ubuntu-24.04.5-live-server-amd64.iso',
    officialUrl: 'https://releases.ubuntu.com/24.04/ubuntu-24.04.5-live-server-amd64.iso',
    sha256: '97f3d7ffb032c3eb3b23d2c8be9cc76e60c2c1f2c0146ba5ba9fe01cafae0fd8',
    sizeMb: 3891,
    suggestedAlias: 'Ubuntu 24.04.5 LTS Server',
    defaultFolder: 'ISO',
    descriptionEs: 'Instalador oficial Ubuntu Server con soporte cloud-init autoinstall.',
    descriptionEn: 'Official Ubuntu Server installer with cloud-init autoinstall support.'
  },
  {
    id: 'debian-12-netinst',
    name: 'Debian 12 Bookworm Netinst',
    version: '12.15.0',
    category: 'LinuxServer',
    arch: 'amd64',
    fileName: 'debian-12.15.0-amd64-netinst.iso',
    officialUrl: 'https://cdimage.debian.org/cdimage/archive/12.15.0/amd64/iso-cd/debian-12.15.0-amd64-netinst.iso',
    sha256: 'cd4462c06aa8892e692c0c4b9c17802f38c8ab8690e85cbfb5ccaa5956e9af17',
    sizeMb: 677,
    suggestedAlias: 'Debian 12.15 Bookworm',
    defaultFolder: 'ISO',
    descriptionEs: 'Instalador oficial de red Debian 12 compatible con preseed.cfg.',
    descriptionEn: 'Official Debian 12 network installer compatible with preseed.cfg.'
  },
  {
    id: 'fedora-44-workstation',
    name: 'Fedora 44 Workstation Live',
    version: '44-1.7',
    category: 'LinuxDesktop',
    arch: 'x86_64',
    fileName: 'Fedora-Workstation-Live-44-1.7.x86_64.iso',
    officialUrl: 'https://download.fedoraproject.org/pub/fedora/linux/releases/44/Workstation/x86_64/iso/Fedora-Workstation-Live-44-1.7.x86_64.iso',
    sha256: '1620295f6a00c27c3208f0c00b8ece4eab1ec69b9002152d97488bf26a426ddf',
    sizeMb: 2720,
    suggestedAlias: 'Fedora 44 Workstation',
    defaultFolder: 'ISO',
    descriptionEs: 'Imagen oficial Fedora 44 Live compatible con Kickstart (ks.cfg).',
    descriptionEn: 'Official Fedora 44 Live image with Kickstart (ks.cfg) support.'
  },
  {
    id: 'linuxmint-22-cinnamon',
    name: 'Linux Mint 22.3 Cinnamon',
    version: '22.3',
    category: 'LinuxDesktop',
    arch: '64bit',
    fileName: 'linuxmint-22.3-cinnamon-64bit.iso',
    officialUrl: 'https://mirrors.edge.kernel.org/linuxmint/stable/22.3/linuxmint-22.3-cinnamon-64bit.iso',
    sha256: 'a081ab202cfda17f6924128dbd2de8b63518ac0531bcfe3f1a1b88097c459bd4',
    sizeMb: 2948,
    suggestedAlias: 'Linux Mint 22.3 Cinnamon',
    defaultFolder: 'ISO',
    descriptionEs: 'Edición oficial Linux Mint LTS con escritorio Cinnamon.',
    descriptionEn: 'Official Linux Mint LTS release with Cinnamon desktop.'
  },
  {
    id: 'archlinux-2026.12',
    name: 'Arch Linux 2026.12.01',
    version: '2026.12.01',
    category: 'LinuxDesktop',
    arch: 'x86_64',
    fileName: 'archlinux-2026.12.01-x86_64.iso',
    officialUrl: 'https://archive.archlinux.org/iso/2026.12.01/archlinux-2026.12.01-x86_64.iso',
    sha256: 'f8afaefe7db7f33017f6b510526f565867b4482977c68e8b2d3b6471f274f468',
    sizeMb: 1271,
    suggestedAlias: 'Arch Linux 2026.12.01',
    defaultFolder: 'ISO',
    descriptionEs: 'Imagen oficial rolling release de Arch Linux.',
    descriptionEn: 'Official Arch Linux rolling release image.'
  },
  {
    id: 'clonezilla-live-3.3',
    name: 'Clonezilla Live',
    version: '3.3.5-12',
    category: 'RescueIT',
    arch: 'amd64',
    fileName: 'clonezilla-live-3.3.5-12-amd64.iso',
    officialUrl: 'https://downloads.sourceforge.net/project/clonezilla/clonezilla_live_stable/3.3.5-12/clonezilla-live-3.3.5-12-amd64.iso',
    sha256: 'd8f41acfa1cd7c97e6f1d6a661aaa5cfe951066667f3913a326993d1640a4a1c',
    sizeMb: 503,
    suggestedAlias: 'Clonezilla Live 3.3',
    defaultFolder: 'ISO',
    descriptionEs: 'Herramienta oficial de clonación de discos y backup bare-metal.',
    descriptionEn: 'Official disk imaging, cloning and bare-metal backup live ISO.'
  },
  {
    id: 'systemrescue-13',
    name: 'SystemRescue',
    version: '13.04',
    category: 'RescueIT',
    arch: 'amd64',
    fileName: 'systemrescue-13.04-amd64.iso',
    officialUrl: 'https://fastly-cdn.system-rescue.org/releases/13.04/systemrescue-13.04-amd64.iso',
    sha256: '0bceef177de6a39b7088a2625ab9100b953470d02948a03fe81f5ee9dba68938',
    sizeMb: 1384,
    suggestedAlias: 'SystemRescue 13.04',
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
