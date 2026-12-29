import SwiftUI
import UniformTypeIdentifiers

struct AppPicker: View {
    let folder: WidgetItem
    let add: ([AppShortcut]) -> Void
    @Environment(\.dismiss) private var dismiss
    @State private var search = ""
    @State private var catalog: [AppShortcut] = []
    @State private var choices: [AppShortcut] = []
    @State private var loading = true
    @FocusState private var searching: Bool

    private var matches: [AppShortcut] {
        let query = search.trimmingCharacters(in: .whitespacesAndNewlines)
        if query.isEmpty { return catalog }
        return catalog.filter {
            $0.name.localizedCaseInsensitiveContains(query) ||
            URL(fileURLWithPath: $0.path).lastPathComponent.localizedCaseInsensitiveContains(query)
        }
    }

    var body: some View {
        VStack(alignment: .leading, spacing: 0) {
            Text("添加到“\(folder.title)”").font(.title2.bold()).lineLimit(1).padding(.bottom, 16)
            HStack {
                Image(systemName: "magnifyingglass").foregroundStyle(.secondary)
                TextField("搜索本机应用", text: $search).textFieldStyle(.plain).focused($searching)
                if !search.isEmpty {
                    Button { search = "" } label: { Image(systemName: "xmark.circle.fill") }.buttonStyle(.plain)
                }
            }.padding(9).background(.secondary.opacity(0.1), in: RoundedRectangle(cornerRadius: 8))
            Group {
                if loading { ProgressView().controlSize(.small) }
                else if matches.isEmpty { Text("未找到应用，可点击下方“浏览…”手动选择。").foregroundStyle(.secondary) }
                else {
                    ScrollView {
                        LazyVStack(spacing: 2) { ForEach(matches) { app in row(app) } }
                    }.id(search)
                }
            }.frame(maxWidth: .infinity, maxHeight: .infinity).padding(.vertical, 12)
            Divider()
            HStack(spacing: 10) {
                Button("浏览…", action: browse)
                Spacer()
                Button("取消") { dismiss() }.keyboardShortcut(.cancelAction)
                Button(choices.isEmpty ? "添加" : "添加 \(choices.count) 个应用") {
                    add(choices)
                    dismiss()
                }.keyboardShortcut(.defaultAction).disabled(choices.isEmpty)
            }.padding(.top, 16)
        }
        .padding(22).frame(width: 460, height: 535)
        .task {
            searching = true
            let apps = await Task.detached(priority: .userInitiated) { AppShortcut.installed() }.value
            if !Task.isCancelled { catalog = apps; loading = false }
        }
    }

    private func row(_ app: AppShortcut) -> some View {
        let existing = folder.apps.contains { $0.id == app.id }
        let checked = choices.contains { $0.id == app.id }
        return Button {
            if checked { choices.removeAll { $0.id == app.id } }
            else { choices.append(app) }
        } label: {
            HStack(spacing: 10) {
                AppIcon(app: app, side: 34)
                Text(app.name).lineLimit(1)
                Spacer()
                if existing { Text("已添加").font(.caption).foregroundStyle(.secondary) }
                else {
                    Image(systemName: checked ? "checkmark.circle.fill" : "circle").font(.system(size: 17))
                        .foregroundStyle(checked ? Color.isle : Color.secondary.opacity(0.45))
                }
            }.padding(.horizontal, 8).padding(.vertical, 4)
            .background(checked ? Color.isle.opacity(0.10) : .clear, in: RoundedRectangle(cornerRadius: 8))
            .contentShape(Rectangle())
        }.buttonStyle(.plain).disabled(existing).help(app.path)
    }

    private func browse() {
        let panel = NSOpenPanel()
        panel.directoryURL = URL(fileURLWithPath: "/Applications")
        panel.allowedContentTypes = [.applicationBundle]
        panel.allowsMultipleSelection = true
        panel.canChooseFiles = true
        panel.canChooseDirectories = false
        panel.prompt = "选择"
        guard panel.runModal() == .OK else { return }
        let apps = panel.urls.compactMap(AppShortcut.init)
        for app in apps where !catalog.contains(where: { $0.id == app.id }) { catalog.insert(app, at: 0) }
        for app in apps where !folder.apps.contains(where: { $0.id == app.id }) && !choices.contains(where: { $0.id == app.id }) {
            choices.append(app)
        }
        search = ""
    }
}
