import Foundation

// An isolated target for the launch test; no personal application is opened.
let marker = Bundle.main.bundleURL.deletingLastPathComponent().appendingPathComponent("launched.txt")
try Data("launched".utf8).write(to: marker)
