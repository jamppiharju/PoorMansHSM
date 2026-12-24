# PoorMansHSM

PoorMansHSM turns a spare Android phone into an offline safe for secret messages. You write a message on one phone, it is encrypted and shown as a QR code, and only the phone it was meant for can open it.

The phones never need the internet, a SIM card or Wi-Fi. They exchange everything by scanning each other's screens.

There are two apps:

| App | Where it runs | What it does |
|---|---|---|
| **PoorMansHSM** | A spare Android phone that is always **offline** | Keeps your keys, and writes and reads secret messages |
| **PoorMansHSM Relay** (optional) | Your ordinary **online** phone or Windows computer | Sends the encrypted messages through Telegram when you are far apart |

- **New here, or not technical?** Start with [How it works](#how-it-works) and follow the [step-by-step guide](#step-by-step-your-first-secret-message).
- **Far from the person you write to?** See [Sending through Telegram](#sending-through-telegram).
- **Using it already?** See [Settings](#settings) and [If something goes wrong](#if-something-goes-wrong).
- **Developer?** Go to [For developers](#for-developers).

> [!WARNING]
> **Besides the Delete key button, four things destroy your keys for good.** There is no backup and nobody can restore them, and messages made for a lost key can never be read again.
> 1. Uninstalling the app or clearing its data.
> 2. Turning off the phone's screen lock (PIN, pattern or password).
> 3. Resetting the phone.
> 4. Choosing [paranoia level 3](#paranoia-level) if the app then sees that the phone is online, even for a moment.

---

## How it works

Think of a mailbox with a slot. Anyone can put a letter in, but only the person with the key can take it out.

| Word in the app | What it means |
|---|---|
| **Key** | Your mailbox. You create it on your phone and give it a name. |
| **Public key** | The slot. It is the QR code you show others so they can write to you. It is safe to share. |
| **Private key** | The key that opens the mailbox. It stays inside your phone and the app never shows it to anyone, not even you. |
| **Contact** | Someone whose public key you have scanned, so you can write to them. |
| **Encrypted message** | A locked letter. It looks like nonsense to everyone except the person it is for. |

The name comes from *hardware security module* (HSM), an expensive device that companies use to guard their keys. This is the poor man's version: an old phone.

### What it is good for

- Passing on a password, a code or a recovery phrase in person, without it ever touching the internet.
- Keeping your private messages on a phone that can't be reached over a network.
- Sending a secret to someone far away, with [Relay](#sending-through-telegram), after you have met once to exchange keys.

### What it does not do

- **It does not prove who wrote a message.** Anyone who has seen your public key can write to you.
- **It does not send anything by itself.** You show a QR code, and the other person scans it. If you are far apart, a separate app can [send it through Telegram](#sending-through-telegram).
- **It is not for long texts.** One message holds about 200 characters.
- **It has not been reviewed by independent security experts.** Don't rely on it where a mistake could put someone in danger.

---

## Step by step: your first secret message

In this example **Anna** wants to send a secret to **Ben**. Each of them has a phone with the app.

```mermaid
sequenceDiagram
    participant A as Anna's phone
    participant B as Ben's phone
    Note over B: 1. Ben creates a key
    B->>A: 2. Anna scans Ben's public key
    Note over A: 3. Anna writes a message
    A->>B: 4. Ben scans the encrypted message
    Note over B: 5. Ben unlocks and reads it
```

### Before you start

Do this on both phones:

1. **Use a spare phone** with Android 6.0 or later and a working camera.
2. **Turn on a screen lock** (PIN, pattern or password) in the phone's settings. Add a fingerprint too if you like. The app can't create keys without a screen lock.
3. **Install the app.** It is not in Google Play. You need the installation file, which ends in `.apk`. Get it from someone you trust, or [build it yourself](#build-an-installation-file). Copy it to the phone with a USB cable, open it and follow Android's instructions.
4. **Take the phone offline.** Turn off Wi-Fi, take out the SIM card and turn off any eSIM. Flight mode alone may not be enough, because the SIM card can still count as active.
5. **Open the app** and unlock it with your fingerprint, face or screen lock.

If the app says **"Locked: this phone is not offline"**, it also says what is still on. It opens when that is turned off.

### 1. Ben creates a key

1. Next to **Your keys**, tap **New key**.
2. Give the key a name, for example `Ben`. Others see this name, so don't put a secret in it.
3. Tap **Create**. Ben's QR code appears.

Ben only does this once. The same key can receive any number of messages, from any number of people.

### 2. Anna adds Ben as a contact

1. Ben keeps his QR code on the screen. He can find it again by tapping the key under **Your keys**.
2. Anna taps **Add contact** and points the camera at Ben's screen. The first time, Android asks for permission to use the camera.
3. Anna types a name for the contact and taps **Save**.

Do this face to face. Then Anna knows that the key really is Ben's and not someone else's.

### 3. Anna writes the message

1. After saving the contact, Anna comes straight to the message page. Later she taps **Ben** under **Write a message**.
2. She types the message. The app shows how much room is left. Letters such as å, ä and ö count as two, and an emoji as four or more.
3. She taps **Create QR code**.

The message is now encrypted. Not even Anna can open it again, so she should make sure that Ben gets it before she taps **Done**. If she leaves the app before creating the QR code, the text is gone.

### 4. Ben scans the message

1. Anna shows her screen.
2. Ben taps **Scan QR code** and points the camera at it.

### 5. Ben reads it

1. Ben unlocks with his fingerprint, face or screen lock. The app asks for every message.
2. The message is shown. It can't be captured in a screenshot, and it disappears when he taps **Hide message** or leaves the app.

**Copy** puts the text on the phone's clipboard, where other apps may be able to read it, so avoid it unless you need it.

Unless Ben has [chosen to keep messages](#keep-messages), it can't be opened from the app again after that. He would need to scan the QR code once more.

**To answer, do the same in the other direction:** Anna creates a key, Ben adds her as a contact and writes back.

### If you are not in the same place

Exchange public keys when you meet. After that, an encrypted message can travel any way you like, because it is useless to everyone but the recipient.

The easiest way is [the Relay app, which uses Telegram](#sending-through-telegram). You can also send a photo:

1. Use another phone to photograph the QR code on Anna's screen, and send the photo as usual.
2. Ben opens the photo on a computer or another phone, and scans it with his offline phone.

Others may still see *that* you sent something and to whom, but not what it says. The name of Ben's key is readable in the QR code.

---

## Sending through Telegram

**PoorMansHSM Relay** is a separate app for your *ordinary* phone or your Windows computer. Think of it as the postman: it carries the locked letters between the offline phones, but it has no key and can't open them. It sends them from your own Telegram account.

![Four screens in Relay: signing in, choosing a person, sending an encrypted message, and showing a received message as a QR code](docs/images/relay-screens.png)

In this example, **Anna** and **Ben** have met and exchanged public keys. Now they live in different cities, and Anna wants to send Ben a secret. Each of them has an offline phone with PoorMansHSM and an ordinary phone or computer with Relay.

```mermaid
sequenceDiagram
    participant A as Anna's offline phone
    participant R as Anna's Relay app
    participant S as Ben's Relay app
    participant B as Ben's offline phone
    Note over A: 1. Anna writes a message
    A->>R: 2. Relay scans the encrypted message
    R->>S: 3. Telegram delivers it
    S->>B: 4. Ben's offline phone scans it
    Note over B: 5. Ben unlocks and reads it
```

> [!IMPORTANT]
> Never install Relay on the offline phone. Relay needs the internet, and the offline phone must not have it.

### Get Relay ready

Anna and Ben each do this once.

1. **Exchange public keys face to face**, as in [step 2 above](#2-anna-adds-ben-as-a-contact). Relay refuses to send public keys, because someone could swap them on the way.
2. **Have a Telegram account.** If you don't, create one with the official Telegram app first.
3. **Install Relay.** There is no ready-made download yet, so ask someone technical to [build it](#build-and-test) for you. It runs on Windows 10 or 11 and on Android 7.0 or later.
4. **Get an API ID and an API hash.** Telegram requires them from every app that isn't its own. Sign in at [my.telegram.org](https://my.telegram.org/apps), choose **API development tools** and create an app. Any name will do. Never share the API hash.
5. **Sign in.** Open Relay, fill in your phone number (with the country code, for example +46), the API ID and the API hash, and tap **Send code**. Enter the code that Telegram sends you, and your password if you use two-step verification in Telegram.

Relay is new, so try it on your own first: send an encrypted message to **Saved Messages**, a chat that only you can see.

### Anna sends

1. On the offline phone, Anna [writes the message](#3-anna-writes-the-message) to Ben and taps **Create QR code**.
2. In Relay, she chooses Ben and taps **Scan QR code to send**.
3. She points the camera at the offline phone.
4. She checks that the right name is shown and taps **Send**.

Relay only accepts encrypted messages, so she can't send readable text by mistake.

### Ben reads

1. In Relay, Ben chooses Anna. The newest message is at the top.
2. He taps **Show QR code**.
3. On his offline phone he taps **Scan QR code** and points it at Relay's screen.
4. He unlocks and [reads the message](#5-ben-reads-it).

Relay doesn't notify you about new messages, but the official Telegram app does if you have it. There the message looks like a long row of random letters. Open Relay to turn it into a QR code.

### What Telegram can see

- **Telegram sees** who you write to, when, and the name of the key. It doesn't see what the message says.
- **Relay has access to your Telegram account**, like any other device where you sign in. Tap **Sign out** in Relay to end it. If you lose the phone or computer, end it from the list of devices in the official Telegram app.
- **Telegram keeps an extra eye on accounts that use unofficial apps.** Ordinary private messages should be fine, but mass messages can get the account blocked.

---

## Settings

Tap **Settings** at the top of the start page.

### Paranoia level

This decides what happens if Wi-Fi is turned on, a SIM is active or the phone gets internet. The app always locks. The level decides what is deleted as well.

| Level | Messages | Keys and contacts | Choose it if |
|---|---|---|---|
| **1** (default) | Kept | Kept | You want protection without the risk of losing anything. |
| **2** | Deleted | Kept | Kept messages must not be left on a phone that has been online. |
| **3** | Deleted | **Deleted** | Losing everything is better than the smallest risk that someone gets in. |

> [!CAUTION]
> Level 3 doesn't ask first. If someone turns on Wi-Fi by mistake, all your keys are gone for good.

The app checks while it is running and when you open it. It can't tell if the phone was online while the app was closed.

### Keep messages

| Choice | What happens |
|---|---|
| **Delete immediately after reading** (default) | Nothing is saved. |
| **2 hours** or **24 hours** | You can open the message again from the start page during that time, counted from when you first read it. |

Kept messages stay encrypted, and you unlock every time you open one. Tap **Delete now** on a message to remove it earlier. If the app isn't running when the time is up, the message is deleted the next time you open the app.

---

## If something goes wrong

| What you see | What to do |
|---|---|
| **Locked: this phone is not offline** | Turn off Wi-Fi, take out the SIM card and turn off any eSIM. The page says which one is still on. |
| **Turn on a screen lock … first** | Set a PIN, pattern or password in the phone's settings, then create the key again. |
| **Camera is off** | Tap **Open settings** and allow the camera. |
| The camera doesn't react to the QR code | Turn up the brightness on the phone that shows the code, hold the phones 15–30 cm apart, and avoid reflections. |
| **Key not found** | The message was made for a key that isn't on this phone. Scan it with the phone where that key was created. |
| **This is your own key** | You scanned your own QR code. The *other* person should scan it to write to you. |
| **You already have a contact named …** | Choose another name. If the person has a new key, delete the old contact first. |
| **The message could not be decrypted** | The message is damaged, or was made for an older key with the same name. Let the sender scan your key again and send a new message. |
| **The key … stopped working when the screen lock was turned off** | The key can't be repaired. Create a new one and let your contacts scan it. |
| The key's page says the key **was created before keys had a lock** | Create a new key, let your contacts scan it, and delete the old one when you no longer need its messages. |
| Android refuses to install an update | **Don't uninstall the app. That deletes your keys.** The new file is probably signed with a different key than the app you have, for example because it was built on another computer. Ask whoever gave you the app for an update signed with the same key. |

**In Relay**

| What you see | What to do |
|---|---|
| **Telegram did not accept the API ID and API hash** | Copy both again from [my.telegram.org](https://my.telegram.org/apps). |
| **Could not reach Telegram** or **The connection to Telegram was lost** | Check the internet connection and tap **Try again**. |
| **This is not an encrypted message** | You scanned or pasted something else. Scan the QR code that the offline phone shows after **Create QR code**. |
| **This is a public key, not a message** | Public keys are exchanged face to face, not through Relay. |
| **The camera is off for this app** | Allow the camera for Relay in the phone's settings. |
| The person isn't in the list | Relay shows people from your Telegram chats and contacts, but not groups, channels or bots. Write to the person once in the official Telegram app. |
| A message is missing | Relay looks through the 100 latest messages in the chat and shows only the encrypted ones. |

### Questions

**What if I lose the phone?**
The finder needs your fingerprint, face or screen lock to open the app or read a message. Use a long PIN. You lose the keys too, so ask your contacts to delete you and scan a new key.

**Can I move my keys to a new phone?**
No. Keys can't leave the phone where they were created. Create new ones on the new phone and let your contacts scan them.

**Can I change my PIN or fingerprint?**
You can change them. Just don't turn the screen lock *off*.

**Can I use Signal instead of Telegram?**
Not in Relay yet.

**Can I write to several people at once?**
No. Each message is made for one contact.

---

## Writing from a Windows computer

There is also a Windows program that can write messages to a phone. It was made for testing. It can't read messages, and a normal computer is less protected than an offline phone, so use two phones for real secrets.

1. **Add the key.** Open the **🔑 Keys** tab, click **📷 Scan from Webcam** and hold the phone's public key in front of the webcam. You can also use **📂 Scan from File**, **📋 Scan from Clipboard**, or paste the text. Then click **⬇️ Import Key**.
2. **Write.** Open the **🔒 Encrypt** tab, choose the key, type the message and click **🔐 Encrypt**.
3. **Hand it over.** Scan the QR code on the computer screen with the phone. You can also use **💾 Save QR Code** or **📋 Copy to Clipboard**, or send it from the **📤 Send** tab.

Importing a key replaces any key with the same name, without asking.

On the **📤 Send** tab, email needs your mail server's settings. WhatsApp, Telegram and Signal only open the app or website, where you finish sending yourself. To send a QR code there you attach the image yourself; for Signal it is already copied, so you can paste it.

---

## For developers

### What you need

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) for the Android app, the libraries and the tests.
- The .NET MAUI Android workload: `dotnet workload install maui-android`.
- Android SDK platform 36 and a JDK (17 or 21). Visual Studio installs both with its .NET MAUI workload.
- [.NET 9 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/9.0), only to run the Windows program.
- Visual Studio 2026 if you want an IDE. Visual Studio 2022 does not support .NET 10.

### Build and test

```bash
git clone https://github.com/jamppiharju/PoorMansHSM.git
cd PoorMansHSM

# Tests
dotnet test tests/PoorMansHSM.Domain.Tests
dotnet test tests/PoorMansHSM.Infrastructure.Tests
dotnet test tests/PoorMansHSM.Maui.Tests
dotnet test tests/PoorMansHSM.Relay.Tests

# Windows program (on Windows)
dotnet run --project TestApplicationForHSM

# Relay (on Windows)
dotnet run --project src/PoorMansHSM.Relay -f net10.0-windows10.0.19041.0
```

Relay for Windows also needs the `maui-windows` workload.

To run the Android app from Visual Studio, open `PoorMansHSM.sln`, set `PoorMansHSM.Maui` as the startup project, choose a device and press F5.

### Build an installation file

```bash
dotnet publish src/PoorMansHSM.Maui -c Release -f net10.0-android -p:AndroidPackageFormat=apk
```

The file is `src/PoorMansHSM.Maui/bin/Release/net10.0-android/publish/com.poormanshsm.maui-Signed.apk`. Install it over USB with `adb install -r <file>`.

For Relay, replace `PoorMansHSM.Maui` with `PoorMansHSM.Relay`. The file is called `com.poormanshsm.relay-Signed.apk`.

Build on Windows. On Linux the build stops with `Failed to resolve assembly: 'ZXing.Net.Maui.Controls'`, because the library's file name is spelled `ZXing.Net.MAUI.Controls` and Linux tells the two apart. Changing the spelling in `ScanCipherPage.xaml` gets past it.

Unless you configure your own signing key, the file is signed with the debug key of the computer that built it. Android only accepts updates signed with the same key, so build every update on the same computer, or [sign with your own key](https://learn.microsoft.com/dotnet/maui/android/deployment/publish-cli) from the start.

### Test version

The test version has a switch, in the settings and on the locked page, that turns off the Wi-Fi and SIM check so that the app can be tried on ordinary phones. Debug builds always have it. Release builds get it with `-p:TestVersion=true`. The app is then called "PoorMansHSM TEST", but it has the same app ID, so it replaces the normal version instead of being installed beside it. Don't use it for real secrets.

### Projects

| Project | Target | Contents |
|---|---|---|
| `src/PoorMansHSM.Domain` | .NET 10 | Entities, interfaces, the text format and public key encryption |
| `src/PoorMansHSM.Infrastructure` | .NET 10 | Encrypted database, contacts, kept messages, audit log and the paranoia levels |
| `src/PoorMansHSM.Migrations` | .NET 10 | Entity Framework Core migrations |
| `src/PoorMansHSM.Maui` | .NET 10 for Android | The phone app, with the Android Keystore, unlocking and the network check |
| `src/PoorMansHSM.Relay` | .NET 10 for Android and Windows | The Relay app (.NET MAUI Blazor Hybrid): camera, clipboard and secure storage |
| `src/PoorMansHSM.Relay.Core` | .NET 10 | Relay's Blazor screens and the Telegram client |
| `TestApplicationForHSM` | .NET 9 for Windows | The Windows program |
| `tests/*` | .NET 10 | Tests for the first two and Relay, and placeholder tests for the phone app |

### Technical details

- **Text format:** `alias:base64`, both for public keys (X.509 SubjectPublicKeyInfo) and encrypted messages. The app tells them apart by trying to read the data as a public key. The text is split at the last colon, so an alias can contain colons.
- **Encryption:** RSA 2048 with OAEP and SHA-1, which allows 214 bytes of UTF-8 text per message. SHA-1 is used because the Android Keystore supports it for OAEP on all Android versions. Its known collision weaknesses don't apply to OAEP.
- **Private keys:** created in the Android Keystore and never exported. They are kept in secure hardware if the phone has it, and the key's page shows whether it does.
- **Unlocking:** on Android 11 and later the Keystore requires an unlock for each decryption. On Android 6 to 10 an unlock is valid for 10 seconds.
- **Database:** SQLite encrypted with SQLCipher. The password is kept in Android SecureStorage.
- **Network:** release builds do not request the internet permission. It locks if Wi-Fi is on, a SIM is active or any network offers internet.
- **Relay:** uses [WTelegramClient](https://github.com/wiz0u/WTelegramClient). The Telegram session file is encrypted with a random key in SecureStorage, which also holds the API ID and API hash. It accepts text in the `alias:base64` format where the data is 256, 384 or 512 bytes and not a public key.
- **Backup:** Android backup is turned off, because the keys can't be moved anyway.

### More documentation

- [SECURITY.md](SECURITY.md): security design and remaining risks
- [CHANGELOG.md](CHANGELOG.md): what has changed
- [QUICK_START.md](QUICK_START.md): code examples for the crypto services

## Questions and bugs

Use [GitHub Issues](https://github.com/jamppiharju/PoorMansHSM/issues). Never include a private message or a screenshot of one.
