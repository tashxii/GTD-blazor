# CLAUDE.md

このファイルは、このリポジトリのコードを扱う際の Claude Code (claude.ai/code) 向けガイダンスです。

## 現状

GTD は Blazor Web App(.NET 10、単一プロジェクト)で、まだ `dotnet new blazor` テンプレートのままです。Home、Counter、Weather はサンプルページであり、ドメインモデル、永続化、認証、アプリケーションサービスはまだありません。

## コマンド

```powershell
dotnet build
dotnet watch --launch-profile https   # ホットリロード。https://localhost:7239 と http://localhost:5162
dotnet run --launch-profile http      # http://localhost:5162 のみ
```

テストプロジェクトと lint の設定はありません。テストプロジェクトを追加する場合は、専用のディレクトリを作り、`GTD.slnx` に登録します。`GTD.csproj` がリポジトリ直下にあるため、既定の glob によってサブディレクトリの `.cs` / `.razor` ファイルもコンパイル対象になります。リポジトリ内に置くプロジェクトは `DefaultItemExcludes` などで `GTD.csproj` から除外するか、リポジトリ直下の外に配置してください。

## アーキテクチャ

- **レンダーモードは全体ではなくページ単位で指定します。** `Program.cs` は Interactive Server のみを登録し、`App.razor` は `<Routes />` をレンダーモードなしで描画するため、ページは既定で静的 SSR です。イベントハンドラーや `@bind` を持つコンポーネントは、自身または親に `@rendermode InteractiveServer` がない限り動作しません(`Counter.razor` を参照)。WebAssembly のクライアントプロジェクトはありません。
- **レイアウトは常に静的です。** `MainLayout` と `NavMenu` は対話型ページの外側で描画されるため、その中では `@onclick` が動作しません。ナビゲーションの開閉は、チェックボックスと通常の JavaScript の `onclick` で実現しています。レイアウト内に対話的な部分が必要な場合は、レンダーモードを指定した別コンポーネントに切り出します。
- **対話型ページはプリレンダリングされます。** そのため `OnInitializedAsync` は 2 回(プリレンダリング時と回線の接続後)実行されます。読み取り専用の非同期データについては、静的 SSR と `[StreamRendering]` を組み合わせる方法が `Weather.razor` にあります。
- **Not Found の処理には入口が 2 つあります。** ルーターの `NotFoundPage` と、`Program.cs` の `UseStatusCodePagesWithReExecute("/not-found")` で、どちらも `Pages/NotFound.razor` を使います。ページのルートとミドルウェアのパスは一致させてください。

## スタイル

Bootstrap は `wwwroot/lib/bootstrap` に直接同梱しています(npm や libman は不使用)。コンポーネントのスタイルはスコープ付きの `.razor.css` に書き、`GTD.styles.css` にバンドルされます。Bootstrap Icons のフォントは含まれていません。`bi-*-nav-menu` の各アイコンは `NavMenu.razor.css` で定義された埋め込み SVG なので、ナビゲーションに新しいアイコンを追加するときは、このファイルにルールを追加する必要があります。
