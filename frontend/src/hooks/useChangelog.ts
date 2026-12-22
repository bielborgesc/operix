import { useState } from 'react';
import { CURRENT_VERSION } from '@/data/changelog';

const STORAGE_KEY = 'operix_last_seen_version';

export function useChangelog() {
  const [hasUnread, setHasUnread] = useState<boolean>(() => {
    const lastSeen = localStorage.getItem(STORAGE_KEY);
    return lastSeen !== CURRENT_VERSION;
  });

  // Never opens by itself: an unseen version only lights the indicator on the Novidades button.
  const [isOpen, setIsOpen] = useState(false);

  const openChangelog = () => {
    setIsOpen(true);
  };

  const closeChangelog = () => {
    setIsOpen(false);
    localStorage.setItem(STORAGE_KEY, CURRENT_VERSION);
    setHasUnread(false);
  };

  return { hasUnread, isOpen, openChangelog, closeChangelog };
}
