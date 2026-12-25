'use strict';

// Zone approval guard.
// Keep ZONES in sync with .github/CODEOWNERS and docs/ARCHITECTURE.md.
// If a PR touches files of a zone owned by someone other than the PR author,
// that zone owner must have an active APPROVED review.

const ZONES = [
  {
    owner: 'Fransizko',
    prefixes: [
      'Assets/Scripts/Gameplay/',
      'Assets/Prefabs/Gameplay/',
      'Assets/Data/Gameplay/',
    ],
    files: [],
  },
  {
    owner: 'toggi36',
    prefixes: [
      'Assets/Scripts/UI/',
      'Assets/Scripts/Levels/',
      'Assets/Prefabs/UI/',
      'Assets/Scenes/Levels/',
      'Assets/Art/',
      'Assets/Audio/',
    ],
    files: [],
  },
  {
    owner: 'Guliyev-Ali',
    prefixes: [
      'Assets/Scripts/Core/',
      'Assets/Scripts/Editor/',
      'Assets/Settings/',
      'Packages/',
      'ProjectSettings/',
      '.github/',
    ],
    files: [
      'Assets/Scenes/Main.unity',
      'Assets/Scenes/Main.unity.meta',
      'AGENTS.md',
    ],
  },
];

function ownerForFile(filename) {
  for (const zone of ZONES) {
    if (zone.files.includes(filename)) {
      return zone.owner;
    }
    if (zone.prefixes.some((prefix) => filename.startsWith(prefix))) {
      return zone.owner;
    }
  }
  return null;
}

module.exports = async ({ github, context, core }) => {
  const pr = context.payload.pull_request;
  if (!pr) {
    core.setFailed('zone-guard: no pull_request in the event payload');
    return;
  }

  const { owner, repo } = context.repo;
  const author = pr.user.login;
  const pullNumber = pr.number;

  const files = await github.paginate(github.rest.pulls.listFiles, {
    owner,
    repo,
    pull_number: pullNumber,
    per_page: 100,
  });

  // zone owner -> list of files in their zone changed by a non-owner
  const pending = new Map();
  for (const file of files) {
    const zoneOwner = ownerForFile(file.filename);
    if (!zoneOwner) {
      continue;
    }
    if (zoneOwner.toLowerCase() === author.toLowerCase()) {
      continue;
    }
    if (!pending.has(zoneOwner)) {
      pending.set(zoneOwner, []);
    }
    pending.get(zoneOwner).push(file.filename);
  }

  if (pending.size === 0) {
    core.info('zone-guard: no changes in foreign zones — zone owner approval is not required.');
    return;
  }

  const reviews = await github.paginate(github.rest.pulls.listReviews, {
    owner,
    repo,
    pull_number: pullNumber,
    per_page: 100,
  });

  // Latest substantive review state per user.
  const latestState = new Map();
  for (const review of reviews) {
    if (!review.user) {
      continue;
    }
    if (!['APPROVED', 'CHANGES_REQUESTED', 'DISMISSED'].includes(review.state)) {
      continue;
    }
    latestState.set(review.user.login.toLowerCase(), review.state);
  }

  const missing = [];
  for (const [zoneOwner, zoneFiles] of pending.entries()) {
    if (latestState.get(zoneOwner.toLowerCase()) !== 'APPROVED') {
      missing.push({ zoneOwner, zoneFiles });
    }
  }

  if (missing.length === 0) {
    core.info('zone-guard: all required zone owner approvals are present.');
    return;
  }

  const lines = ['Требуется апрув владельца зоны для изменений в чужой зоне:'];
  for (const item of missing) {
    lines.push('');
    lines.push(`@${item.zoneOwner} — ${item.zoneFiles.length} файл(ов):`);
    for (const filename of item.zoneFiles.slice(0, 10)) {
      lines.push(`  - ${filename}`);
    }
    if (item.zoneFiles.length > 10) {
      lines.push(`  - ... и ещё ${item.zoneFiles.length - 10}`);
    }
  }
  lines.push('');
  lines.push('Попроси владельца зоны нажать Approve (Files changed → Review changes).');

  core.setFailed(lines.join('\n'));
};
