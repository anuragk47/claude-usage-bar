import AppKit
import Combine
import Sparkle

/// Mac updates, via Sparkle. Checks the latest GitHub release's appcast.xml once a day; the
/// update is checked against the EdDSA key in Info.plist before it's installed.
///
/// A menu bar app is rarely the active app, so a found update doesn't pop a window over
/// whatever the person is doing ("gentle reminders"): the menu shows "Update to …" instead,
/// and Sparkle's window opens when they click it.
///
/// For testing, point it at another appcast:
///   defaults write com.anurag.claudeusagebar updateFeedURL https://…/appcast.xml
@MainActor
final class Updater: NSObject, ObservableObject, SPUUpdaterDelegate, SPUStandardUserDriverDelegate {
    /// The version waiting to be installed, found by a background check. Shown in the menu.
    @Published private(set) var availableVersion: String?

    private var controller: SPUStandardUpdaterController!

    /// False when the build has no signing key yet (a test build before the key is set up):
    /// Sparkle refuses to start without one, so the update items stay hidden.
    private(set) var isEnabled = false

    override init() {
        super.init()
        controller = SPUStandardUpdaterController(startingUpdater: false, updaterDelegate: self, userDriverDelegate: self)
        let key = Bundle.main.object(forInfoDictionaryKey: "SUPublicEDKey") as? String ?? ""
        guard !key.isEmpty, !key.hasPrefix("REPLACE_") else { return }
        do {
            try controller.updater.start()
            isEnabled = true
        } catch {
            NSLog("Claude Usage: updater didn't start: \(error.localizedDescription)")
        }
    }

    var canCheckForUpdates: Bool { isEnabled && controller.updater.canCheckForUpdates }

    var automaticallyChecks: Bool {
        get { controller.updater.automaticallyChecksForUpdates }
        set { controller.updater.automaticallyChecksForUpdates = newValue }
    }

    func checkForUpdates() {
        // The app has no windows of its own; bring Sparkle's to the front.
        NSApp.activate(ignoringOtherApps: true)
        controller.checkForUpdates(nil)
    }

    // MARK: SPUUpdaterDelegate

    func feedURLString(for updater: SPUUpdater) -> String? {
        UserDefaults.standard.string(forKey: "updateFeedURL")
    }

    // MARK: SPUStandardUserDriverDelegate
    // This protocol isn't marked main-actor in Sparkle's headers, but Sparkle calls it on the main
    // thread; nonisolated + assumeIsolated keeps the compiler happy in every Swift language mode.

    nonisolated var supportsGentleScheduledUpdateReminders: Bool { true }

    nonisolated func standardUserDriverShouldHandleShowingScheduledUpdate(_ update: SUAppcastItem, andInImmediateFocus immediateFocus: Bool) -> Bool {
        // Right after launch Sparkle may show it straight away; otherwise the menu item does.
        immediateFocus
    }

    nonisolated func standardUserDriverWillHandleShowingUpdate(_ handleShowingUpdate: Bool, forUpdate update: SUAppcastItem, state: SPUUserUpdateState) {
        let version = update.displayVersionString
        let background = !state.userInitiated
        MainActor.assumeIsolated {
            if handleShowingUpdate { NSApp.activate(ignoringOtherApps: true) }
            if background { availableVersion = version }
        }
    }

    nonisolated func standardUserDriverDidReceiveUserAttention(forUpdate update: SUAppcastItem) {
        MainActor.assumeIsolated { availableVersion = nil }
    }

    nonisolated func standardUserDriverWillFinishUpdateSession() {
        MainActor.assumeIsolated { availableVersion = nil }
    }
}
