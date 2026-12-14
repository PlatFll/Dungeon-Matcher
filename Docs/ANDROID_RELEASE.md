# Dungeon Matcher on Google Play

SmallHold Games · Android · 1.0.0 · First version code 1

## While Google checks the account

- [ ] Open **Save my passwords.cmd** from `%USERPROFILE%\SmallHold Games\Signing\Dungeon Matcher` while screen sharing and recording are off. Save both entries in your password manager under separate names. Check the entries before closing the window. Keep the recovery password available independently of this PC.
- [ ] Copy the encrypted recovery folder from `D:\SmallHold Games\Recovery\Dungeon Matcher` to offline storage you control. A second internal drive helps if one drive fails, but both drives travel with the same computer. Keep the password separately. Do not send keys, password files or recovery copies to anyone.
- [ ] Secure the owner account with two-step verification and recovery options. Finish [identity verification](https://support.google.com/googleplay/android-developer/answer/10841920?hl=en) and any [Android device check](https://support.google.com/googleplay/android-developer/answer/14316361?hl=en) on the Play Console dashboard. The device check for new personal accounts uses the Play Console mobile app on a physical, non-rooted phone running Android 10 or later.
- [ ] Pick a public support email. Decide on pricing **before** offering the game free. Google [does not allow switching a free app to paid](https://support.google.com/googleplay/android-developer/answer/6334373?hl=en) under the same ID.
- [ ] Check your account type. A studio display name alone does not make the account an organization. If the account is personal, line up 15–20 willing testers so a few can drop out without restarting your qualifying period.

## Local builds

Use the branch containing the Android release tools. Select the Android build profile in Unity 6000.3.19f1 with Android Build Support, SDK, NDK and OpenJDK. Keep Custom Keystore off. The release helper uses the Windows user profile that holds the upload key. Use the dedicated menu for both exports.

| Dungeon Matcher → Android | Result |
|---|---|
| Build Testing APK | Creates a locally installable **Dungeon Matcher Test** with the Android debug certificate and ID `com.smallholdgames.dungeonmatcher.playtest`. |
| Build Google Play Release | Creates a signed, non-development AAB with ID `com.smallholdgames.dungeonmatcher`. Signs locally and verifies before exposing the final output. |
| Verify Release | Checks an existing AAB against the project's current version and code, package ID, pinned upload certificate, JAR signature, manifest and bundle configuration. |
| Advance Android Version Code | Increments the integer code for a future upload only after confirmation. Change the player-facing version in Player Settings separately. |

Verified exports are in `Builds/Android/<version>-<code>/<UTC timestamp>/`. Send friends only the playtest APK for direct installs. The old `com.blank.dungeonmatcher`, the playtest app and the Play release have separate private progress. Keep an old installation if you still need its data. Never install a debug-signed APK with the Play ID on a phone intended for update testing.

## First upload after verification

1. [Create the game](https://support.google.com/googleplay/android-developer/answer/9859152?hl=en) in the intended developer account. Use **Dungeon Matcher**, default language English, type Game and your chosen pricing. Confirm the developer name **SmallHold Games** and enter the contact email. Review the permanent package identifier before the first upload.
2. Open **Testing → Internal testing** and create a release. Keep [Play App Signing](https://support.google.com/googleplay/android-developer/answer/9842756?hl=en) enabled with a Google-generated app signing key for Play. If the same signing identity must work on other stores, review this choice before enrolling.
3. Upload only the signed `.aab` from the Play release folder. Compare the **upload certificate** SHA-256 in Play Console with the local receipt. The **app signing certificate** normally has a different fingerprint. The Play private signing key stays with Google. The upload private key stays local.
4. Add a tester list, supply release notes, review errors and start the internal rollout. Share the opt-in link. Internal testing and sideloaded APKs do not count toward the closed-test requirement.
5. Install from Play. Check first launch, tutorial, menus, saves and Continue in airplane mode. Test backgrounding during a load, card choice and combat, then resume. Check low-memory devices, a 16 KB device and a cutout phone. On the next build, update in place through Play and confirm progress, gold, character, mastery and current run survive. Keep a record of feedback, device model and build code.

## Before closed testing and production

- [ ] Use the prepared store assets archive for the icon, feature graphic, phone/tablet screenshots, English listing and launch notes. Review every claim against the submitted build. Set category, countries and support details.
- [ ] Publish the [privacy policy](https://support.google.com/googleplay/android-developer/answer/10144311?hl=en) at a public, non-editable, non-geofenced web address. Add it to Play Console and include the policy or a link inside the game. No policy screen or link was identified in the 1.0.0 game sources. Plan a new build with a higher version code once the policy is ready.
- [ ] Complete app access, ads, target audience, content rating and all other declarations shown by Play Console. Review [Data safety](https://support.google.com/googleplay/android-developer/answer/10787469?hl=en) using actual SDK behavior. The Android manifest includes internet access. Unity Ads and Unity Analytics flags are off, but the project has a Cloud project ID and the [engine diagnostics switch](https://docs.unity.com/en-us/engine/6000.3/manual/unity-editor/editor-settings-reference/comp-manager-group/diagnostics-settings) is on. Check Unity Dashboard and network behavior before declaring what is collected. Offline gameplay does not establish that nothing leaves the device.
- [ ] If this is a **personal account created after November 13, 2023**, run a [closed test](https://support.google.com/googleplay/android-developer/answer/14151465?hl=en) with at least **12 testers continuously opted in for 14 days**. Anyone moving from the internal track must [opt out of internal first](https://support.google.com/googleplay/android-developer/answer/9845334?hl=en). Ask them to play and report issues. Apply for production access and describe actual engagement and improvements. Organization accounts should follow the requirements shown in their own dashboard.
- [ ] Review the pre-launch report and resolve blocking issues. After production access, [prepare the production release](https://support.google.com/googleplay/android-developer/answer/9859348?hl=en). Use **Add from library** for an identical tested bundle. For any new binary, use a higher version code, rebuild, verify, retest and upload. Review distribution, submit for review and confirm the rollout status. Monitor Android vitals and feedback.

## Key recovery

Use the local recovery instructions and the backed-up encrypted PKCS12 file. Never commit private stores, passwords or local recovery files. If you lose both copies or suspect compromise, the account owner can request an [upload key reset](https://support.google.com/googleplay/android-developer/answer/9842756?hl=en). After Google confirms the new upload certificate, update the public fingerprint in `Tools/AndroidRelease.ps1`, recreate the protected credentials and recheck both positive and negative verification cases.
