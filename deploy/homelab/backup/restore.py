#!/usr/bin/env python3
"""Gendannelse af en backup fra backup.py (step 24).

Tjekker først manifest.json: alle filer skal findes med samme størrelse og SHA-256, ellers ændres intet. Derefter erstattes databaserne og
nøglerne i <projekt>/app_dbs/ (app.db, log.db med -wal og -shm og keys/), og app_files/ tømmes og pakkes ud fra backuppen. Til sidst tjekkes
de gendannede databaser med PRAGMA integrity_check. Kører scriptet som root (i containeren), får filerne appens bruger (--owner, standard
1654:1654 som i Microsofts .NET-images), så appen kan skrive i dem igen.

Appen skal være stoppet (docker compose stop api web), og --yes skal med, fordi de nuværende data slettes. Tag en backup først.

Brug: python restore.py <backupmappe> [--data /data] [--owner 1654:1654] --yes
"""
import argparse
import hashlib
import json
import os
import pathlib
import shutil
import sqlite3
import stat
import sys
import tarfile

DATABASE_FILES = ('app.db', 'app.db-wal', 'app.db-shm', 'log.db', 'log.db-wal', 'log.db-shm')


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


def verify(backup: pathlib.Path) -> dict:
    manifest_path = backup / 'manifest.json'
    if not manifest_path.is_file():
        raise SystemExit(f'{backup} har ingen manifest.json og er ikke en backup fra backup.py.')

    manifest = json.loads(manifest_path.read_text(encoding='utf-8'))
    for name, expected in manifest['files'].items():
        path = backup / name
        if not path.is_file() or path.stat().st_size != expected['bytes'] or sha256(path) != expected['sha256']:
            raise SystemExit(f'{name} mangler eller er ændret siden backuppen. Intet er gendannet.')
    return manifest


def chown_tree(root: pathlib.Path, owner: tuple[int, int] | None) -> None:
    if owner is None:
        return
    for path in [root, *root.rglob('*')]:
        os.chown(path, *owner, follow_symlinks=False)


def restore_project(backup: pathlib.Path, data: pathlib.Path, project: str, owner: tuple[int, int] | None) -> list[str]:
    source, target = backup / project, data / project
    dbs, files = target / 'app_dbs', target / 'app_files'
    dbs.mkdir(parents=True, exist_ok=True)
    files.mkdir(parents=True, exist_ok=True)

    # Databaserne og nøglerne: kun de kendte navne slettes, så andet i mappen bliver.
    for name in DATABASE_FILES:
        (dbs / name).unlink(missing_ok=True)
    if (dbs / 'keys').exists():
        remove_tree(dbs / 'keys')
    for path in sorted((source / 'app_dbs').iterdir()):
        if path.is_dir():
            shutil.copytree(path, dbs / path.name)
        else:
            shutil.copy2(path, dbs / path.name)

    # Filerne: app_files tømmes og pakkes ud. filter='data' afviser stier uden for mappen, links ud af den og specielle filer.
    for child in files.iterdir():
        if child.is_dir() and not child.is_symlink():
            remove_tree(child)
        else:
            child.chmod(stat.S_IREAD | stat.S_IWRITE)
            child.unlink()
    archive = source / 'app_files.tar.gz'
    if archive.is_file():
        with tarfile.open(archive, 'r:gz') as tar:
            tar.extractall(files, filter='data')

    results = []
    for name in ('app.db', 'log.db'):
        if (dbs / name).is_file():
            connection = sqlite3.connect(dbs / name)
            try:
                result = connection.execute('PRAGMA integrity_check').fetchone()[0]
            finally:
                connection.close()
            if result != 'ok':
                raise SystemExit(f'{project}/{name}: integrity_check gav "{result}" efter gendannelsen.')
            results.append(name)

    chown_tree(dbs, owner)
    chown_tree(files, owner)
    return results


def main() -> int:
    parser = argparse.ArgumentParser(description='Gendannelse af en backup af Personlig assistent.')
    parser.add_argument('backup', help='Backupmappen, fx /backups/2026-11-28_023000.')
    parser.add_argument('--data', default='/data', help='Mappen med <projekt>/app_dbs og <projekt>/app_files (standard /data).')
    parser.add_argument('--owner', default='1654:1654', help='Ejer af de gendannede filer, når scriptet kører som root (standard 1654:1654).')
    parser.add_argument('--yes', action='store_true', help='Bekræft, at de nuværende data må slettes og erstattes.')
    args = parser.parse_args()

    backup, data = pathlib.Path(args.backup), pathlib.Path(args.data)
    manifest = verify(backup)
    if not args.yes:
        raise SystemExit('Backuppen er i orden. Kør igen med --yes for at erstatte de nuværende data (appen skal være stoppet).')

    owner = None
    if hasattr(os, 'geteuid') and os.geteuid() == 0:
        uid, gid = (int(x) for x in args.owner.split(':'))
        owner = (uid, gid)

    for project in manifest['projects']:
        databases = restore_project(backup, data, project, owner)
        print(f'{project}: gendannet ({", ".join(databases) or "ingen databaser"} er i orden).')
    print(f'Backuppen fra {manifest["created"]} er gendannet. Start appen igen: docker compose start api web')
    return 0


if __name__ == '__main__':
    sys.exit(main())
