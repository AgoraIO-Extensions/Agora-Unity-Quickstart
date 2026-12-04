"""Exercise the actual result footer without building Unity or sending messages."""
from pathlib import Path
import os
import subprocess
import unittest

ROOT = Path(__file__).resolve().parents[2]
SCRIPT = ROOT / 'ci/build/build_mac.sh'
SDK = 'https://artifactory-api.bj2.agoralab.co/artifactory/CSDC_repo/Unity_SDK_Build/user/run/sdk.zip'
APP = 'https://artifactory-api.bj2.agoralab.co/artifactory/CSDC_repo/Unity_Demo_Build/user/run/Unity_Demo_2.3.1_Android.zip'


class DemoResultTest(unittest.TestCase):
    def run_footer(self, uploads, **overrides):
        text = SCRIPT.read_text()
        footer = text.split('# Rehoboam\'s existing compile parser', 1)[1]
        footer = '# Rehoboam\'s existing compile parser' + footer.split('upload_file_array_str=', 1)[0]
        variables = dict(SDK_Version='2.3.1', SDK_Url=SDK,
                         agora_unity_quickstart_branch='release/rtm-2.x',
                         RTC='false', RTM='true', Build_Android='true', Build_Win='false',
                         Build_Mac='false', Build_IOS='false', Build_IOS_SIGN='false')
        variables.update(overrides)
        # Only our fixture is supplied; execute the real footer, not the Job body.
        shell = 'set -e\nupload_file_array=()\n'
        for i, url in enumerate(uploads):
            variables[f'TEST_UPLOAD_{i}'] = url
            shell += f'upload_file_array+=("$TEST_UPLOAD_{i}")\n'
        return subprocess.run(['bash', '-c', shell + footer], cwd=ROOT,
                              env={**os.environ, **variables}, text=True, capture_output=True, check=True).stdout

    def test_current_uploads_and_exact_source_use_standard_parser_markers(self):
        output = self.run_footer([APP])
        self.assertEqual(output.count('[Pipeline Center]JOB_RESULT_TEXT START'), 1)
        self.assertEqual(output.count('[Pipeline Center]JOB_RESULT_TEXT END'), 1)
        self.assertIn('Source SDK: ' + SDK, output)
        self.assertIn('Example branch: release/rtm-2.x', output)
        self.assertIn('Example commit: ' + subprocess.check_output(
            ['git', 'rev-parse', 'HEAD'], cwd=ROOT, text=True).strip(), output)
        self.assertIn('RTC: false; RTM: true', output)
        self.assertIn(APP, output)
        self.assertNotIn('Unity_Demo_2.3.1_Mac', output)

    def test_rtc_and_each_uploaded_platform_are_preserved(self):
        urls = [APP.replace('_Android.zip', '_' + platform + '.zip') for platform in
                ('Android', 'Mac', 'x86', 'x86_64', 'unityexample_C', 'unityexample_D', 'unityexample_E')]
        output = self.run_footer(urls, RTC='true', RTM='false', SDK_Version='4.7.0',
                                 agora_unity_quickstart_branch='main', Build_Win='true',
                                 Build_Mac='true', Build_IOS='true', Build_IOS_SIGN='true')
        for url in urls:
            self.assertIn(url, output)
        self.assertIn('RTC: true; RTM: false', output)
        self.assertIn('Example branch: main', output)
        self.assertIn('iOS signing=true', output)

    def test_no_uploaded_apps_are_not_replaced_with_old_links(self):
        output = self.run_footer([])
        self.assertIn('No Demo artifacts uploaded.', output)
        self.assertNotIn('/Unity_Demo_Build/', output)

    def test_failure_before_footer_does_not_report_success(self):
        text = SCRIPT.read_text()
        self.assertLess(text.index('upload_file_array+=('), text.index('JOB_RESULT_TEXT START'))
        footer = text[text.index('# Rehoboam\'s existing compile parser'):]
        result = subprocess.run(['bash', '-c', 'set -e\nfalse\n' + footer],
                                cwd=ROOT, text=True, capture_output=True)
        self.assertNotEqual(result.returncode, 0)
        self.assertNotIn('JOB_RESULT_TEXT START', result.stdout)


if __name__ == '__main__':
    unittest.main()
