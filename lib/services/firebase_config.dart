/// Firebase project the game saves player data to (free Spark plan).
///
/// These values identify the project; they are not secrets. Access is
/// controlled by Firebase Authentication plus the Firestore security rules in
/// `firebase/firestore.rules`.
class FirebaseConfig {
  static const String apiKey = 'AIzaSyCelIuGZdZ_JksuEmaksWoO4HREyKTyNw4';
  static const String projectId = 'twin-penguin-rush';

  /// Android package + signing-certificate SHA-1, sent with requests in case
  /// the API key is restricted to this Android app.
  static const String androidPackage = 'com.twinpenguin.twin_penguin_rush';
  static const String androidCertSha1 = 'D5062C9FB67DAA19AC3B19A7593F71D32F1EE762';

  static bool get isConfigured => apiKey.isNotEmpty && projectId.isNotEmpty;
}

/// App version reported with player data (from pubspec via the build tool).
const String kAppVersion = String.fromEnvironment('FLUTTER_BUILD_NAME', defaultValue: '1.2.2');
