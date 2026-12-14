# CLAUDE.md

このファイルは、このリポジトリのコードを扱う際の Claude Code (claude.ai/code) 向けガイダンスです。

## 概要

自分専用の GTD アプリ。Blazor Web App(.NET 10)+ Ant Design Blazor + EF Core / SQLite。自宅 PC で常時稼働し、スマホからは Tailscale 経由で使う前提のため、ログイン機能はない。

実装は段階的に進めている。

1. 済: タスクの記録、整理、締め切り、完了一覧、ダッシュボード
2. 済: プロジェクト、週次レビュー
3. 未着手: 自動起動と Tailscale の設定

作らないと決めたもの: 通知、繰り返し、優先度、タグ、コンテキスト、検索、手動の並べ替え、共有、オフライン対応、バックアップ機能。

## コマンド

```powershell
dotnet build GTD.slnx
dotnet watch --launch-profile https   # https://localhost:7239 と http://localhost:5162
dotnet test GTD.slnx
dotnet test GTD.slnx --filter "FullyQualifiedName~TaskItemTests"

# モデルを変えたらマイグレーションを追加する(起動時に自動で適用される)
dotnet tool restore
dotnet dotnet-ef migrations add <名前> -o Data/Migrations --project GTD.csproj
```

SQLite では外部キーの追加などがテーブルの作り直しになり、トランザクションで保護されない。生成されたマイグレーションを確認し、`AddProjectsAndReviews` のように避けられる場合は書き換えること。

データは `%LOCALAPPDATA%\GTD\gtd.db`(OneDrive の同期対象外)にあり、開発時の起動でも同じ実データを使う。動作確認では、環境変数 `DataDirectory` で別のフォルダーを指定すること。

テストプロジェクトは `GTD.csproj` の配下にあるため、`DefaultItemExcludes` で `tests/**` を除外している。リポジトリ内に別のプロジェクトを足すときも除外が必要。

## アーキテクチャ

- **ルールは `Tasks/TaskItem.cs` に集約する。** 状態の移り変わり(完了の取り消しで元の状態に戻る、連絡待ちから外すと相手と日数を消す、など)は `MoveTo` / `Reopen` だけで行う。`TaskService` は操作ごとに DbContext を作る。
- **日時は UTC、締め切りは `DateOnly`。** 「今日」は `Clock.cs` の拡張メソッド(PC の時刻)で求め、`DateTime.Now` や `ToLocalTime()` は直接使わない。テストでは `TimeProvider` を差し替える。
- **ページは静的 SSR、一覧だけが対話型。** 各ページは `<TaskList Filter="..." @rendermode="InteractiveServer" />` のような対話型コンポーネントを置くだけで、`MainLayout` と `NavMenu` は常に静的なので `@onclick` は動作しない。プリレンダリングがあるため、`TaskList` の読み込みは 2 回走る。
- **一覧の条件と並び順は `Tasks/TaskFilter.cs` に集約する。** ページから対話型の `TaskList` へ渡すため、JSON にできる値だけを持つ record にしている。
- **未完了のタスクを持つプロジェクトは完了にならない。** 完了の操作は `ProjectService.CompleteAsync` が拒否し、完了済みプロジェクトのタスクを未完了に戻すと、`TaskItem` がプロジェクトも未完了に戻す(そのため `Project` を読み込んでから変更すること)。
- **レビューの対象期間は保存しない。** 前回と今回のレビューの日時から、対象の完了タスクをその都度求める。`/review?step=N` と段階を URL に持たせ、再読み込みしても続きから再開できる。
- **記録欄 `CaptureForm` は Blazor のイベントを使わない。** スマホで回線が切れていても記録できるよう、`/capture` への通常のフォーム送信にしている。同じ理由で、`ReconnectModal` は画面を覆わず(`showModal()` ではなく `show()`)、記録欄に入力中の文字があれば自動の再読み込みもしない。
- **Not Found の処理には入口が 2 つある。** ルーターの `NotFoundPage` と、`Program.cs` の `UseStatusCodePagesWithReExecute("/not-found")`。ページのルートとパスを一致させること。

## UI

- Ant Design Blazor を使う(Bootstrap は削除済み)。ポップアップやモーダルなど JavaScript が必要なものは、対話型コンポーネントの中でしか動作しない。静的な部分では `Card` や `Icon` のような表示だけのもの、または `ant-btn` などの CSS クラスを使う。
- `Modal` 標準の OK ボタンは、入力エラーがあってもダイアログを閉じる。フォームを入れるときは `TaskEditor` のように `Footer` を自前にする。
- `TextArea` に `MinRows` や `AutoSize` を指定すると、JavaScript のエラーが出る(1.6.2)。`Rows` を使う。
- 画面の文言は日本語。カルチャは `Program.cs` で `ja-JP` に固定している。幅 640px 以下では、ナビゲーションが画面下部のタブになる。
