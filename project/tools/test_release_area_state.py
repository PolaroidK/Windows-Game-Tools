"""Prüft die Freigabe von Dokumentationsänderungen ohne echte Releases."""
from pathlib import Path
import subprocess
import os
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[2]
HELPER = ROOT / 'project/tools/ReleaseAreaState.ps1'


class ReleaseAreaTest(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.root = Path(self.temp.name)
        self.git('init', '-q')
        self.git('config', 'user.name', 'Synthetischer Test')
        self.git('config', 'user.email', 'test@example.invalid')
        (self.root / '.gitattributes').write_text('* text=auto\n', encoding='utf-8')
        self.write('project/aoe-iv/UEBERBLICK.md', 'Alt')
        self.write('project/aoe-iv/app.cs', 'App')
        self.write('project/aoe-iv/tools/Publish-LocalRelease.ps1', 'Ursprüngliche Hilfe')
        self.commit()
        self.tag = self.git('rev-parse', 'HEAD')

    def tearDown(self):
        self.temp.cleanup()

    def git(self, *args):
        return subprocess.check_output(['git', '-C', str(self.root), *args], text=True, stderr=subprocess.PIPE).strip()

    def write(self, name, content):
        path = self.root / name
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(content, encoding='utf-8', newline='')

    def commit(self):
        self.git('add', '--all')
        self.git('commit', '-qm', 'Synthetischer Stand')

    def check(self):
        env = dict(os.environ, RELEASE_TEST_HELPER=str(HELPER), RELEASE_TEST_ROOT=str(self.root), RELEASE_TEST_TAG=self.tag)
        return subprocess.run(['pwsh', '-NoProfile', '-Command',
            ". $env:RELEASE_TEST_HELPER; Test-ReleaseAreaState -Root $env:RELEASE_TEST_ROOT -Area 'aoe-iv' -TagCommit $env:RELEASE_TEST_TAG"],
            capture_output=True, text=True, env=env)

    def test_allowed_overview_and_pinned_helper(self):
        self.write('project/aoe-iv/UEBERBLICK.md', 'Neuer Hinweis')
        self.write('project/aoe-iv/tools/Publish-LocalRelease.ps1',
                   (ROOT / 'project/aoe-iv/tools/Publish-LocalRelease.ps1').read_text(encoding='utf-8'))
        self.commit()
        result = self.check()
        self.assertEqual(result.returncode, 0, result.stderr)

    def test_source_change_is_blocked(self):
        self.write('project/aoe-iv/app.cs', 'Geänderte App')
        self.commit()
        self.assertNotEqual(self.check().returncode, 0)

    def test_installer_document_is_blocked(self):
        self.write('project/aoe-iv/AoE4-Cheat-Tasten/BEDIENUNG.md', 'Anderes Installer-Dokument')
        self.commit()
        self.assertNotEqual(self.check().returncode, 0)

    def test_unapproved_exporter_change_is_blocked(self):
        self.write('project/aoe-iv/tools/Publish-LocalRelease.ps1', 'Andere Hilfe')
        self.commit()
        self.assertNotEqual(self.check().returncode, 0)


if __name__ == '__main__':
    unittest.main()
