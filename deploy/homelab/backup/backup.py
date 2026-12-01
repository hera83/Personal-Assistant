#!/usr/bin/env python3
"""Backup af Personlig assistent (step 24).

For hvert projekt (api og web) kopieres databaserne i app_dbs/ med SQLite's backup-API, så kopien er konsistent, også mens appen kører,
nøglerne i app_dbs/keys/ (login-cookies, anti-forgery og VAPID til push) og filerne i app_files/ (dokumenter med versioner og papirkurv,
mødelyd, billeder og stemmer) som en tar.gz. Kopierne tjekkes med PRAGMA integrity_check, og alt står med størrelse og SHA-256 i
manifest.json, som restore.py tjekker før en gendannelse. Backups ud over --keep slettes, ældste først.

Kun standardbiblioteket, så scriptet kører i en lille container (docker-compose.backup.yml) og på en computer med Python 3.12 eller nyere.
Indeholder aldrig secrets: de står i .env, som skal gemmes for sig (README.md).

Brug: python backup.py [--data /data] [--backups /backups] [--keep 14] [--projects api web]
"""
import argparse
import datetime
import hashlib
import json
import os
import pathlib
import re
import shutil
import sqlite3
import stat
import sys
import tarfile

FORMAT = 1
DATABASES = ('app.db', 'log.db')
NAME = re.compile(r'^\d{4}-\d{2}-\d{2}_\d{6}$')


def remove_tree(path: pathlib.Path) -> None:
    """Sletter en mappe, også filer og mapper med skrivebeskyttelse (som Windows kopierer med fra originalen)."""
    def retry(function, target, _):
        os.chmod(target, stat.S_IREAD | stat.S_IWRITE | stat.S_IEXEC)
        function(target)

    shutil.rmtree(path, onexc=retry)


def sha256(path: pathlib.Path) -> str:
    digest = hashlib.sha256()
    with path.open('rb') as stream:
        for block in iter(lambda: stream.read(1024 * 1024), b''):
            digest.update(block)
    return digest.hexdigest()


def backup_database(source: pathlib.Path, target: pathlib.Path) -> str:
    """Konsistent kopi med SQLite's backup-API (læser hele databasen under én læselås) og resultatet af integrity_check."""
    src = sqlite3.connect(source, timeout=60)
    dst = sqlite3.connect(target)
    try:
        src.backup(dst)
        return dst.execute('PRAGMA integrity_check').fetchone()[0]
    finally:
        dst.close()
        src.close()


def backup_project(data: pathlib.Path, destination: pathlib.Path, project: str) -> dict:
    root = data / project
    if not root.is_dir():
        raise SystemExit(f'Mappen {root} findes ikke. Er volumes for {project} sat op (docker-compose.backup.yml)?')

    target = destination / project
    (target / 'app_dbs').mkdir(parents=True)
    entry = {'databases': {}, 'keys': [], 'files': None}
    for name in DATABASES:
        source = root / 'app_dbs' / name
        if source.is_file():
            result = backup_database(source, target / 'app_dbs' / name)
            if result != 'ok':
                raise SystemExit(f'{project}/{name}: integrity_check gav "{result}". Backuppen er ikke gemt.')
            entry['databases'][name] = result

    keys = root / 'app_dbs' / 'keys'
    if keys.is_dir():
        shutil.copytree(keys, target / 'app_dbs' / 'keys')
        entry['keys'] = sorted(p.name for p in (target / 'app_dbs' / 'keys').iterdir() if p.is_file())

    files = root / 'app_files'
    if files.is_dir():
        archive = target / 'app_files.tar.gz'
        count = 0
        with tarfile.open(archive, 'w:gz') as tar:
            for path in sorted(files.rglob('*')):
                tar.add(path, arcname=path.relative_to(files).as_posix(), recursive=False)
                count += path.is_file()
        entry['files'] = count
    return entry


def rotate(backups: pathlib.Path, keep: int) -> list[str]:
    """Sletter de ældste backups ud over keep. Kun mapper med et backupnavn og et manifest slettes."""
    found = sorted(p for p in backups.iterdir() if p.is_dir() and NAME.match(p.name) and (p / 'manifest.json').is_file())
    removed = []
    for old in found[:max(0, len(found) - keep)]:
        remove_tree(old)
        removed.append(old.name)
    return removed


def main() -> int:
    parser = argparse.ArgumentParser(description='Backup af Personlig assistent (api og web).')
    parser.add_argument('--data', default='/data', help='Mappen med <projekt>/app_dbs og <projekt>/app_files (standard /data).')
    parser.add_argument('--backups', default='/backups', help='Mappen, backupperne gemmes i (standard /backups).')
    parser.add_argument('--keep', type=int, default=14, help='Så mange backups beholdes (standard 14). 0 sletter ingen.')
    parser.add_argument('--projects', nargs='+', default=['api', 'web'])
    args = parser.parse_args()

    data, backups = pathlib.Path(args.data), pathlib.Path(args.backups)
    backups.mkdir(parents=True, exist_ok=True)
    started = datetime.datetime.now().astimezone()
    name = started.strftime('%Y-%m-%d_%H%M%S')
    work = backups / (name + '.tmp')
    if work.exists():
        remove_tree(work)

    # Backuppen skrives i en .tmp-mappe og får først sit navn, når alt er tjekket, så en halv backup aldrig ligner en hel.
    manifest = {'format': FORMAT, 'created': started.isoformat(timespec='seconds'), 'projects': {}, 'files': {}}
    try:
        for project in args.projects:
            manifest['projects'][project] = backup_project(data, work, project)
        for path in sorted(p for p in work.rglob('*') if p.is_file()):
            manifest['files'][path.relative_to(work).as_posix()] = {'bytes': path.stat().st_size, 'sha256': sha256(path)}
        (work / 'manifest.json').write_text(json.dumps(manifest, indent=2, ensure_ascii=False), encoding='utf-8')
        work.rename(backups / name)
    except BaseException:
        if work.exists():
            remove_tree(work)
        raise

    total = sum(f['bytes'] for f in manifest['files'].values())
    removed = rotate(backups, args.keep) if args.keep > 0 else []
    seconds = (datetime.datetime.now().astimezone() - started).total_seconds()
    print(f'Backup {name}: {len(manifest["files"])} filer, {total / 1024 / 1024:.1f} MB på {seconds:.1f} s.')
    for project, entry in manifest['projects'].items():
        print(f'  {project}: databaser {", ".join(entry["databases"]) or "ingen"}, {len(entry["keys"])} nøgler, {entry["files"] or 0} filer i app_files')
    if removed:
        print(f'  Slettet: {", ".join(removed)}')
    return 0


if __name__ == '__main__':
    sys.exit(main())
