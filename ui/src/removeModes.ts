// 📡 Signals → https://194-242-56-10.sslip.io/m/gh
import type {DiskRemoveMode, Platform} from './types';

/** The system's bin, as the host names it: Windows "Çöp Kutusu", macOS "Çöp Sepeti". */
export const TRASH: Record<Platform, {name: string; to: string; os: string}> = {
  windows: {name: 'Çöp Kutusu', to: "Çöp Kutusu'na", os: 'Windows'},
  macos: {name: 'Çöp Sepeti', to: "Çöp Sepeti'ne", os: 'macOS'},
};

type Wording = {title: (what: string) => string; description: string; action: string};

/** Wording for the three ways to remove files, shared by the disk, folder and Xcode pages. */
export function removeWording(platform: Platform): Record<DiskRemoveMode, Wording> {
  const bin = TRASH[platform];
  const bigFile =
    platform === 'windows'
      ? ` ${bin.to} sığmayacak kadar büyük bir dosya için Windows kalıcı silmeden önce ayrıca sorar.`
      : " Finder'da Geri Koy ile eski yerine dönerler.";
  return {
    trash: {
      title: what => `${what} ${bin.to} taşınsın mı?`,
      description: `Dosyalar ${bin.os} ${bin.to} gider; geri istersen oradan geri yüklersin.${bigFile}`,
      action: `${bin.to} taşı`,
    },
    quarantine: {
      title: what => `${what} karantinaya alınsın mı?`,
      description: 'Dosyalar aynı diskteki Clearo karantinasına taşınır ve Geçmiş sayfasından geri alınabilir; süre dolunca kalıcı silinir.',
      action: 'Karantinaya al',
    },
    delete: {
      title: what => `${what} kalıcı olarak silinsin mi?`,
      description: `Bu işlem geri alınamaz: dosyalar ${bin.to} gitmez ve Clearo da geri getiremez.`,
      action: 'Kalıcı olarak sil',
    },
  };
}
