// WinCleaner - Lang.cs: saved settings (settings.ini) and UI translations.
//
// Copyright (c) 2026 Nickollasgarroio - https://github.com/Nickollasgarroio
// Support the project: https://buymeacoffee.com/nickollasgarroio
//
// License: WinCleaner Non-Commercial License (see the LICENSE file).
// - Free to use, modify, fork and share, for non-commercial purposes only.
// - Selling it, or using it in a paid product or service, requires written permission.
// - Keep this notice and the LICENSE file in every copy and fork.
// - Keep, visible in the app, the GitHub link above and the Buy Me a Coffee icon with its link.
// - Modified versions must say they were changed.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace WinCleaner
{
    static class Settings
    {
        public static string Lang = "en";
        public static bool Dark;
        public static bool FastMode = true; // launch asking for administrator rights to use the MFT reader
        public static HashSet<string> Unprotected = new HashSet<string>(StringComparer.OrdinalIgnoreCase); // built-in rules turned off

        static string FilePath { get { return Path.Combine(Application.StartupPath, "settings.ini"); } }

        public static void Load()
        {
            try
            {
                if (!File.Exists(FilePath)) return;
                foreach (var line in File.ReadAllLines(FilePath))
                {
                    int i = line.IndexOf('=');
                    if (i <= 0) continue;
                    string k = line.Substring(0, i).Trim().ToLowerInvariant(), v = line.Substring(i + 1).Trim();
                    if (k == "lang" && L.Codes.Contains(v)) Lang = v;
                    else if (k == "dark") Dark = v == "1";
                    else if (k == "fast") FastMode = v != "0";
                    else if (k == "unprotected")
                        foreach (var r in v.Split('|')) if (r.Trim().Length > 0) Unprotected.Add(r.Trim());
                }
            }
            catch { }
        }

        public static void Save()
        {
            File.WriteAllLines(FilePath, new[] {
                "lang=" + Lang,
                "dark=" + (Dark ? "1" : "0"),
                "fast=" + (FastMode ? "1" : "0"),
                "unprotected=" + string.Join("|", Unprotected)
            });
        }
    }

    // UI text: the key is the English text; the array holds pt, es, ru, ja, zh.
    static class L
    {
        public static readonly string[] Codes = { "en", "pt", "es", "ru", "ja", "zh" };
        public static readonly string[] Names = { "English", "Português (Brasil)", "Español", "Русский", "日本語", "中文 (简体)" };

        static readonly Dictionary<string, string[]> T_ = new Dictionary<string, string[]>();
        static void A(string en, string pt, string es, string ru, string ja, string zh) { T_[en] = new[] { pt, es, ru, ja, zh }; }

        public static string T(string en)
        {
            if (en == null || Settings.Lang == "en") return en;
            string[] t;
            if (!T_.TryGetValue(en, out t)) return en;
            int i = Array.IndexOf(new[] { "pt", "es", "ru", "ja", "zh" }, Settings.Lang);
            return i >= 0 ? t[i] : en;
        }

        public static string F(string en, params object[] args) { return string.Format(T(en), args); }

        static L()
        {
            A("Disk cleanup", "Limpeza de disco", "Limpieza de disco", "Очистка диска", "ディスククリーンアップ", "磁盘清理");
            A("Find the files and folders that take up the most space.", "Encontre os arquivos e pastas que mais ocupam espaço.", "Encuentra los archivos y carpetas que más espacio ocupan.", "Найдите файлы и папки, которые занимают больше всего места.", "容量を最も使っているファイルとフォルダーを見つけます。", "找出占用空间最多的文件和文件夹。");
            A("Overview", "Visão geral", "Resumen", "Обзор", "概要", "概览");
            A("Fast mode (admin)", "Modo rápido (admin)", "Modo rápido (admin)", "Быстрый режим (админ)", "高速モード (管理者)", "快速模式（管理员）");
            A("Settings", "Configurações", "Configuración", "Настройки", "設定", "设置");
            A("Choose folder", "Escolher pasta", "Elegir carpeta", "Выбрать папку", "フォルダーを選択", "选择文件夹");
            A("Scan", "Analisar", "Analizar", "Анализ", "スキャン", "扫描");
            A("Cancel", "Cancelar", "Cancelar", "Отмена", "キャンセル", "取消");
            A("Items per category", "Itens por categoria", "Elementos por categoría", "Элементов в категории", "カテゴリごとの項目数", "每类项目数");
            A("Protected items", "Itens protegidos", "Elementos protegidos", "Защищённые элементы", "保護された項目", "受保护的项目");
            A("Send to Recycle Bin", "Enviar para a Lixeira", "Enviar a la Papelera", "Отправлять в корзину", "ごみ箱に送る", "移到回收站");
            A("Move to Recycle Bin", "Mover para a Lixeira", "Mover a la Papelera", "Переместить в корзину", "ごみ箱に移動", "移到回收站");
            A("Delete", "Apagar", "Eliminar", "Удалить", "削除", "删除");
            A("Delete permanently","Apagar de vez", "Eliminar definitivamente", "Удалить навсегда", "完全に削除", "永久删除");
            A("Stop scan", "Parar análise", "Detener análisis", "Остановить анализ", "スキャンを停止", "停止扫描");
            A("Back to results", "Voltar aos resultados", "Volver a los resultados", "Назад к результатам", "結果に戻る", "返回结果");
            A("Disk overview", "Visão geral do disco", "Resumen del disco", "Обзор диска", "ディスクの概要", "磁盘概览");
            A("Largest folders", "Maiores pastas", "Carpetas más grandes", "Самые большие папки", "最大のフォルダー", "最大的文件夹");
            A("Largest files", "Maiores arquivos", "Archivos más grandes", "Самые большие файлы", "最大のファイル", "最大的文件");
            A("Temporary files", "Arquivos temporários", "Archivos temporales", "Временные файлы", "一時ファイル", "临时文件");
            A("Cache / temp folders", "Pastas de cache / temp", "Carpetas de caché / temp", "Папки кэша / temp", "キャッシュ / 一時フォルダー", "缓存 / 临时文件夹");
            A("Videos", "Vídeos", "Vídeos", "Видео", "動画", "视频");
            A("Audio", "Áudio", "Audio", "Аудио", "オーディオ", "音频");
            A("Images", "Imagens", "Imágenes", "Изображения", "画像", "图片");
            A("Installers and archives", "Instaladores e compactados", "Instaladores y comprimidos", "Установщики и архивы", "インストーラーと圧縮ファイル", "安装包和压缩包");
            A("Old (unchanged for 1+ year)", "Antigos (sem mudar há +1 ano)", "Antiguos (sin cambios hace +1 año)", "Старые (не менялись более года)", "古いファイル (1年以上未変更)", "旧文件（超过1年未修改）");
            A("Folder contents", "Conteúdo da pasta", "Contenido de la carpeta", "Содержимое папки", "フォルダーの内容", "文件夹内容");
            A("More filters", "Mais filtros", "Más filtros", "Ещё фильтры", "その他のフィルター", "更多筛选");
            A("Name", "Nome", "Nombre", "Имя", "名前", "名称");
            A("Size", "Tamanho", "Tamaño", "Размер", "サイズ", "大小");
            A("Path", "Caminho", "Ruta", "Путь", "パス", "路径");
            A("Modified", "Modificado", "Modificado", "Изменён", "更新日時", "修改时间");
            A("Notes", "Obs.", "Notas", "Прим.", "備考", "备注");
            A("Protected", "Protegido", "Protegido", "Защищён", "保護", "受保护");
            A("Folder", "Pasta", "Carpeta", "Папка", "フォルダー", "文件夹");
            A("Disk usage", "Uso do disco", "Uso del disco", "Использование диска", "ディスク使用量", "磁盘使用情况");
            A("in use", "em uso", "en uso", "занято", "使用中", "已使用");
            A("Total capacity", "Capacidade total", "Capacidad total", "Общий объём", "総容量", "总容量");
            A("Used space", "Espaço usado", "Espacio usado", "Занято", "使用済み", "已用空间");
            A("Free space", "Espaço livre", "Espacio libre", "Свободно", "空き容量", "可用空间");
            A("Search by name or path", "Buscar por nome ou caminho", "Buscar por nombre o ruta", "Поиск по имени или пути", "名前またはパスで検索", "按名称或路径搜索");
            A("Up one folder", "Pasta acima", "Carpeta superior", "На уровень вверх", "上のフォルダー", "上一级");
            A("Open in Explorer", "Abrir no Explorer", "Abrir en el Explorador", "Открыть в проводнике", "エクスプローラーで開く", "在资源管理器中打开");
            A("Open folder in Explorer", "Abrir pasta no Explorer", "Abrir carpeta en el Explorador", "Открыть папку в проводнике", "フォルダーをエクスプローラーで開く", "在资源管理器中打开文件夹");
            A("View folder contents", "Ver conteúdo da pasta", "Ver contenido de la carpeta", "Показать содержимое папки", "フォルダーの内容を表示", "查看文件夹内容");
            A("Show in containing folder", "Mostrar na pasta onde está", "Mostrar en su carpeta", "Показать в папке", "含まれているフォルダーで表示", "在所在文件夹中显示");
            A("Copy path", "Copiar caminho", "Copiar ruta", "Копировать путь", "パスをコピー", "复制路径");
            A("Mark / unmark for deletion", "Marcar / desmarcar para apagar", "Marcar / desmarcar para eliminar", "Отметить / снять отметку", "削除対象に設定 / 解除", "标记 / 取消标记删除");
            A("Select all files in this folder", "Selecionar todos os arquivos desta pasta", "Seleccionar todos los archivos de esta carpeta", "Выбрать все файлы в этой папке", "このフォルダーのファイルをすべて選択", "选择此文件夹中的所有文件");
            A("Mark all in list", "Marcar todos da lista", "Marcar todos de la lista", "Отметить все в списке", "リストをすべて選択", "标记列表中全部");
            A("Unmark all", "Desmarcar todos", "Desmarcar todos", "Снять все отметки", "すべて選択解除", "全部取消标记");
            A("Protect this item", "Proteger este item", "Proteger este elemento", "Защитить этот элемент", "この項目を保護", "保护此项目");
            A("Delete...", "Apagar...", "Eliminar...", "Удалить...", "削除...", "删除...");
            A("Choose a drive or folder and click Scan. Right-click an item for more options.", "Escolha um disco ou pasta e clique em Analisar. Clique com o botão direito num item para mais opções.", "Elige un disco o carpeta y haz clic en Analizar. Haz clic derecho en un elemento para más opciones.", "Выберите диск или папку и нажмите «Анализ». Щёлкните элемент правой кнопкой для других действий.", "ドライブまたはフォルダーを選んで「スキャン」をクリックします。項目を右クリックするとその他の操作ができます。", "选择一个磁盘或文件夹并点击“扫描”。右键点击项目可查看更多选项。");
            A("No items marked", "Nenhum item marcado", "Ningún elemento marcado", "Ничего не отмечено", "選択された項目はありません", "未标记任何项目");
            A("{0} item selected  •  {1}", "{0} item selecionado  •  {1}", "{0} elemento seleccionado  •  {1}", "Выбран {0} элемент  •  {1}", "{0} 件選択  •  {1}", "已选 {0} 个项目  •  {1}");
            A("{0} items selected  •  {1}", "{0} itens selecionados  •  {1}", "{0} elementos seleccionados  •  {1}", "Выбрано элементов: {0}  •  {1}", "{0} 件選択  •  {1}", "已选 {0} 个项目  •  {1}");
            A("Scanning {0}  ·  {1:N0} files  ·  {2}  ·  {3}", "Analisando {0}  ·  {1:N0} arquivos  ·  {2}  ·  {3}", "Analizando {0}  ·  {1:N0} archivos  ·  {2}  ·  {3}", "Анализ {0}  ·  файлов: {1:N0}  ·  {2}  ·  {3}", "{0} をスキャン中  ·  {1:N0} ファイル  ·  {2}  ·  {3}", "正在扫描 {0}  ·  {1:N0} 个文件  ·  {2}  ·  {3}");
            A("Now in: ", "Agora em: ", "Ahora en: ", "Сейчас: ", "現在: ", "当前：");
            A("Preparing...", "Preparando...", "Preparando...", "Подготовка...", "準備中...", "准备中...");
            A("Stopping the scan...", "Parando a análise...", "Deteniendo el análisis...", "Остановка анализа...", "スキャンを停止中...", "正在停止扫描...");
            A("Scanning... see the progress in the bar below.", "Analisando... veja o progresso na barra abaixo.", "Analizando... mira el progreso en la barra de abajo.", "Идёт анализ... прогресс показан внизу.", "スキャン中... 下のバーで進捗を確認できます。", "正在扫描……请查看下方进度条。");
            A("Reading the NTFS index (MFT): {0}%", "Lendo o índice do NTFS (MFT): {0}%", "Leyendo el índice NTFS (MFT): {0}%", "Чтение индекса NTFS (MFT): {0}%", "NTFS インデックス (MFT) を読み込み中: {0}%", "正在读取 NTFS 索引 (MFT)：{0}%");
            A("Organizing the results...", "Organizando os resultados...", "Organizando los resultados...", "Обработка результатов...", "結果を整理中...", "正在整理结果...");
            A("Cancelled.", "Cancelado.", "Cancelado.", "Отменено.", "キャンセルしました。", "已取消。");
            A("Done:", "Concluído:", "Completado:", "Готово:", "完了:", "完成：");
            A("{0:N0} files, {1} scanned in {2:N1}s ({3} mode).", "{0:N0} arquivos, {1} analisados em {2:N1}s (modo {3}).", "{0:N0} archivos, {1} analizados en {2:N1}s (modo {3}).", "Файлов: {0:N0}, {1} за {2:N1} с (режим: {3}).", "{0:N0} 個のファイル、{1} を {2:N1} 秒でスキャン ({3} モード)。", "共 {0:N0} 个文件，{1}，用时 {2:N1} 秒（{3} 模式）。");
            A("parallel", "paralelo", "paralelo", "параллельный", "並列", "并行");
            A("fast (MFT)", "rápido (MFT)", "rápido (MFT)", "быстрый (MFT)", "高速 (MFT)", "快速 (MFT)");
            A(" Partial result.", " Resultado parcial.", " Resultado parcial.", " Частичный результат.", " 部分的な結果です。", " 部分结果。");
            A(" Reading the MFT failed ({0}); used parallel mode instead.", " A leitura da MFT falhou ({0}), usei o modo paralelo.", " Falló la lectura de la MFT ({0}); se usó el modo paralelo.", " Не удалось прочитать MFT ({0}), использован параллельный режим.", " MFT の読み込みに失敗したため ({0})、並列モードを使用しました。", " 读取 MFT 失败（{0}），已改用并行模式。");
            A("Scanning the drive...", "Analisando o disco...", "Analizando el disco...", "Анализ диска...", "ディスクをスキャン中...", "正在扫描磁盘...");
            A("Click Scan to see the largest folders and files on this drive.", "Clique em Analisar para ver as maiores pastas e arquivos deste disco.", "Haz clic en Analizar para ver las carpetas y archivos más grandes de este disco.", "Нажмите «Анализ», чтобы увидеть самые большие папки и файлы на этом диске.", "「スキャン」をクリックすると、このドライブの最大のフォルダーとファイルが表示されます。", "点击“扫描”查看此磁盘上最大的文件夹和文件。");
            A("Largest folders in {0}", "Maiores pastas em {0}", "Carpetas más grandes en {0}", "Самые большие папки в {0}", "{0} 内の最大のフォルダー", "{0} 中最大的文件夹");
            A("Local Disk", "Disco local", "Disco local", "Локальный диск", "ローカル ディスク", "本地磁盘");
            A("{0} free", "{0} livres", "{0} libres", "свободно {0}", "空き {0}", "可用 {0}");
            A("Choose a valid drive or folder.", "Escolha um disco ou pasta válido.", "Elige un disco o carpeta válido.", "Выберите правильный диск или папку.", "有効なドライブまたはフォルダーを選んでください。", "请选择有效的磁盘或文件夹。");
            A("Tick the box of the items you want to delete.", "Marque a caixinha dos itens que deseja apagar.", "Marca la casilla de los elementos que quieres eliminar.", "Отметьте элементы, которые хотите удалить.", "削除したい項目のチェックボックスをオンにしてください。", "请勾选要删除的项目。");
            A("These items are protected and will not be deleted:", "Estes itens são protegidos e não serão apagados:", "Estos elementos están protegidos y no se eliminarán:", "Эти элементы защищены и не будут удалены:", "次の項目は保護されているため削除されません:", "以下项目受保护，不会被删除：");
            A("Send {0} items ({1}) to the Recycle Bin?", "Enviar {0} itens ({1}) para a Lixeira?", "¿Enviar {0} elementos ({1}) a la Papelera?", "Отправить в корзину элементов: {0} ({1})?", "{0} 個の項目 ({1}) をごみ箱に送りますか?", "将 {0} 个项目（{1}）移到回收站？");
            A("PERMANENTLY DELETE {0} items ({1})?", "APAGAR DE VEZ {0} itens ({1})?", "¿ELIMINAR DEFINITIVAMENTE {0} elementos ({1})?", "УДАЛИТЬ НАВСЕГДА элементов: {0} ({1})?", "{0} 個の項目 ({1}) を完全に削除しますか?", "永久删除 {0} 个项目（{1}）？");
            A("This CANNOT be undone.", "Isso NÃO pode ser desfeito.", "Esto NO se puede deshacer.", "Это НЕЛЬЗЯ отменить.", "この操作は元に戻せません。", "此操作无法撤销。");
            A("Confirm", "Confirmar", "Confirmar", "Подтверждение", "確認", "确认");
            A("... and {0} more", "... e mais {0}", "... y {0} más", "... и ещё {0}", "...ほか {0} 件", "……以及另外 {0} 个");
            A("{0} items removed ({1}).", "{0} itens removidos ({1}).", "{0} elementos eliminados ({1}).", "Удалено элементов: {0} ({1}).", "{0} 個の項目を削除しました ({1})。", "已删除 {0} 个项目（{1}）。");
            A("Deleting {0} items ({1})...", "Excluindo {0} itens ({1})...", "Eliminando {0} elementos ({1})...", "Удаление элементов: {0} ({1})...", "{0} 個の項目を削除しています ({1})...", "正在删除 {0} 个项目（{1}）...");
            A("Deletion cancelled.", "Exclusão cancelada.", "Eliminación cancelada.", "Удаление отменено.", "削除をキャンセルしました。", "已取消删除。");
            A(" {0} failed."," {0} com erro.", " {0} con error.", " Ошибок: {0}.", " {0} 件失敗しました。", " {0} 个失败。");
            A("Some items were not deleted", "Alguns itens não foram apagados", "Algunos elementos no se eliminaron", "Некоторые элементы не удалены", "一部の項目は削除されませんでした", "部分项目未被删除");
            A("not found (or path too long to delete from here)", "não encontrado (ou caminho longo demais para apagar por aqui)", "no encontrado (o ruta demasiado larga para eliminar desde aquí)", "не найден (или путь слишком длинный для удаления отсюда)", "見つかりません (またはパスが長すぎてここから削除できません)", "未找到（或路径过长，无法在此删除）");
            A("Could not read the folder:", "Não foi possível ler a pasta:", "No se pudo leer la carpeta:", "Не удалось прочитать папку:", "フォルダーを読み取れませんでした:", "无法读取文件夹：");
            A("{0} files in {1} marked. Protected items are left out.", "{0} arquivos de {1} marcados. Itens protegidos ficam de fora.", "{0} archivos de {1} marcados. Los protegidos quedan fuera.", "Отмечено файлов в {1}: {0}. Защищённые пропущены.", "{1} の {0} 個のファイルを選択しました。保護された項目は除外されます。", "已标记 {1} 中的 {0} 个文件。受保护的项目已排除。");
            A("{0} folders and {1} files in {2}. Double-click a folder to open it.", "{0} pastas e {1} arquivos em {2}. Clique duas vezes numa pasta para entrar nela.", "{0} carpetas y {1} archivos en {2}. Haz doble clic en una carpeta para entrar.", "Папок: {0}, файлов: {1} в {2}. Дважды щёлкните папку, чтобы открыть её.", "{2} に {0} 個のフォルダーと {1} 個のファイルがあります。フォルダーをダブルクリックすると開きます。", "{2} 中有 {0} 个文件夹和 {1} 个文件。双击文件夹可进入。");
            A("Reopens WinCleaner as administrator to read the NTFS index (MFT): scanning a whole drive becomes much faster.", "Reabre o WinCleaner como administrador para ler o índice do NTFS (MFT): a análise de um disco inteiro fica muito mais rápida.", "Reabre WinCleaner como administrador para leer el índice NTFS (MFT): analizar un disco entero es mucho más rápido.", "Перезапускает WinCleaner от имени администратора для чтения индекса NTFS (MFT): анализ всего диска становится намного быстрее.", "管理者として WinCleaner を開き直し、NTFS インデックス (MFT) を読み込みます。ドライブ全体のスキャンが大幅に速くなります。", "以管理员身份重新打开 WinCleaner 以读取 NTFS 索引 (MFT)：扫描整个磁盘会快得多。");
            A("Language", "Idioma", "Idioma", "Язык", "言語", "语言");
            A("Appearance", "Aparência", "Apariencia", "Оформление", "外観", "外观");
            A("Dark mode", "Modo escuro", "Modo oscuro", "Тёмная тема", "ダークモード", "深色模式");
            A("Protected folders and files", "Pastas e arquivos protegidos", "Carpetas y archivos protegidos", "Защищённые папки и файлы", "保護されたフォルダーとファイル", "受保护的文件夹和文件");
            A("Windows items protected by default. Untick an item to allow deleting it (not recommended). Drive roots and the profile folders in Users are always protected.",
              "Itens do Windows protegidos por padrão. Desmarque um item para permitir apagá-lo (não recomendado). A raiz dos discos e as pastas de perfil em Users ficam sempre protegidas.",
              "Elementos de Windows protegidos por defecto. Desmarca un elemento para permitir eliminarlo (no recomendado). La raíz de los discos y las carpetas de perfil en Users siempre están protegidas.",
              "Элементы Windows, защищённые по умолчанию. Снимите отметку, чтобы разрешить удаление (не рекомендуется). Корни дисков и папки профилей в Users защищены всегда.",
              "既定で保護されている Windows の項目です。チェックを外すと削除できるようになります (推奨しません)。ドライブのルートと Users 内のプロフィール フォルダーは常に保護されます。",
              "默认受保护的 Windows 项目。取消勾选即可允许删除（不推荐）。磁盘根目录和 Users 中的用户文件夹始终受保护。");
            A("Your protected items", "Seus itens protegidos", "Tus elementos protegidos", "Ваши защищённые элементы", "ユーザー定義の保護項目", "您的受保护项目");
            A(@"One item per line. With \ = path (protects everything inside), e.g. D:\Projects. Without \ = name anywhere, accepts * and ?, e.g. *.docx. # = comment.",
              @"Um item por linha. Com \ = caminho (protege tudo dentro), ex.: D:\Projetos. Sem \ = nome em qualquer lugar, aceita * e ?, ex.: *.docx. # = comentário.",
              @"Un elemento por línea. Con \ = ruta (protege todo lo que contiene), ej.: D:\Proyectos. Sin \ = nombre en cualquier lugar, acepta * y ?, ej.: *.docx. # = comentario.",
              @"Один элемент на строку. С \ — путь (защищает всё внутри), напр. D:\Projects. Без \ — имя в любом месте, можно * и ?, напр. *.docx. # — комментарий.",
              @"1 行に 1 項目。\ を含む = パス (中身もすべて保護)。例: D:\Projects。\ なし = 任意の場所の名前 (* と ? を使用可)。例: *.docx。# = コメント。",
              @"每行一项。含 \ = 路径（保护其中所有内容），例如 D:\Projects。不含 \ = 任意位置的名称，支持 * 和 ?，例如 *.docx。# = 注释。");
            A("Scanning", "Análise", "Análisis", "Анализ", "スキャン", "扫描");
            A("Always open in fast mode (asks for administrator permission on launch)", "Abrir sempre no modo rápido (pede permissão de administrador ao abrir)", "Abrir siempre en modo rápido (pide permiso de administrador al abrir)", "Всегда запускать в быстром режиме (запрашивает права администратора)", "常に高速モードで起動する (起動時に管理者権限を求めます)", "始终以快速模式打开（启动时请求管理员权限）");
            A("Made by", "Feito por", "Hecho por", "Автор:", "作者:", "作者：");
            A("Free for non-commercial use.", "Grátis para uso não comercial.", "Gratis para uso no comercial.", "Бесплатно для некоммерческого использования.", "非営利目的での利用は無料です。", "非商业用途免费。");
            A("About", "Sobre", "Acerca de", "О программе", "このアプリについて", "关于");
            A("If WinCleaner helped you, you can support the project:", "Se o WinCleaner te ajudou, você pode apoiar o projeto:", "Si WinCleaner te ayudó, puedes apoyar el proyecto:", "Если WinCleaner вам помог, вы можете поддержать проект:", "WinCleaner が役に立ったら、プロジェクトを支援できます:", "如果 WinCleaner 对你有帮助，可以支持这个项目：");
            A("Consider buying me a coffee! Thank you!", "Considere me pagar um café! Obrigado!", "¡Considera invitarme un café! ¡Gracias!", "Угостите меня кофе! Спасибо!", "コーヒーをおごっていただけると嬉しいです！ありがとう！", "考虑请我喝杯咖啡吧！谢谢！");
            A("Checking...", "Verificando...", "Comprobando...", "Проверка...", "確認中...", "正在检查...");
            A("Up to date", "Atualizado", "Actualizado", "Актуальная версия", "最新です", "已是最新");
            A("{0} available", "{0} disponível", "{0} disponible", "Доступна {0}", "{0} が利用可能", "{0} 可用");
            A("Could not check for updates", "Não foi possível verificar atualizações", "No se pudo buscar actualizaciones", "Не удалось проверить обновления", "更新を確認できませんでした", "无法检查更新");
            A("Version {0} installed", "Versão {0} instalada", "Versión {0} instalada", "Установлена версия {0}", "バージョン {0} がインストール済み", "已安装版本 {0}");
            A("Update to {0}", "Atualizar para {0}", "Actualizar a {0}", "Обновить до {0}", "{0} に更新", "更新到 {0}");
            A("Check for updates", "Verificar se há atualizações", "Buscar actualizaciones", "Проверить обновления", "更新を確認", "检查更新");
            A("Other versions", "Outras versões", "Otras versiones", "Другие версии", "他のバージョン", "其他版本");
            A("No other versions available", "Nenhuma outra versão disponível", "No hay otras versiones disponibles", "Других версий нет", "他のバージョンはありません", "没有其他可用版本");
            A("Install version {0}? WinCleaner will restart and the current scan results will be lost.", "Instalar a versão {0}? O WinCleaner vai reiniciar e os resultados da análise atual serão perdidos.", "¿Instalar la versión {0}? WinCleaner se reiniciará y se perderán los resultados del análisis actual.", "Установить версию {0}? WinCleaner перезапустится, и результаты текущего анализа будут потеряны.", "バージョン {0} をインストールしますか? WinCleaner が再起動し、現在のスキャン結果は失われます。", "安装版本 {0}？WinCleaner 将重启，当前扫描结果会丢失。");
            A("Installing {0}...", "Instalando {0}...", "Instalando {0}...", "Установка {0}...", "{0} をインストール中...", "正在安装 {0}...");
            A("Update failed", "Falha na atualização", "Error al actualizar", "Ошибка обновления", "更新に失敗しました", "更新失败");
            A("Could not install the update: {0}", "Não foi possível instalar a atualização: {0}", "No se pudo instalar la actualización: {0}", "Не удалось установить обновление: {0}", "更新をインストールできませんでした: {0}", "无法安装更新：{0}");
            A("The downloaded file failed the integrity check.", "O arquivo baixado não passou na verificação de integridade.", "El archivo descargado no superó la comprobación de integridad.", "Загруженный файл не прошёл проверку целостности.", "ダウンロードしたファイルの整合性を確認できませんでした。", "下载的文件未通过完整性检查。");
            A("The downloaded file does not match the release version.", "O arquivo baixado não corresponde à versão da release.", "El archivo descargado no coincide con la versión publicada.", "Загруженный файл не соответствует версии выпуска.", "ダウンロードしたファイルがリリースのバージョンと一致しません。", "下载的文件与发布版本不符。");
            A("Save", "Salvar", "Guardar", "Сохранить", "保存", "保存");
            A("Saved.", "Salvo.", "Guardado.", "Сохранено.", "保存しました。", "已保存。");
            A("The app needs to restart to apply this change. Restart now?", "O app precisa reiniciar para aplicar essa mudança. Reiniciar agora?", "La app necesita reiniciarse para aplicar este cambio. ¿Reiniciar ahora?", "Чтобы применить изменение, нужно перезапустить приложение. Перезапустить сейчас?", "この変更を適用するにはアプリの再起動が必要です。今すぐ再起動しますか?", "需要重启应用才能应用此更改。现在重启吗？");
            A("Turn off protection?", "Desativar proteção?", "¿Desactivar la protección?", "Отключить защиту?", "保護を解除しますか?", "关闭保护？");
            A("\"{0}\" is part of Windows or of installed programs.\n\nDeleting files or folders here can:\n•  stop Windows from starting;\n•  break programs and drivers;\n•  cause data loss or require reinstalling Windows.\n\nItems sent to the Recycle Bin can sometimes be restored, but permanently deleted items cannot. Only turn off protection if you know exactly what you are doing.",
              "\"{0}\" faz parte do Windows ou de programas instalados.\n\nApagar arquivos ou pastas daqui pode:\n•  impedir o Windows de iniciar;\n•  quebrar programas e drivers;\n•  causar perda de dados ou exigir reinstalar o sistema.\n\nItens enviados para a Lixeira às vezes podem ser restaurados, mas itens apagados de vez não. Só desative a proteção se souber exatamente o que está fazendo.",
              "\"{0}\" forma parte de Windows o de programas instalados.\n\nEliminar archivos o carpetas de aquí puede:\n•  impedir que Windows arranque;\n•  dañar programas y controladores;\n•  causar pérdida de datos o exigir reinstalar el sistema.\n\nLos elementos enviados a la Papelera a veces se pueden restaurar, pero los eliminados definitivamente no. Desactiva la protección solo si sabes exactamente lo que haces.",
              "«{0}» — часть Windows или установленных программ.\n\nУдаление файлов или папок отсюда может:\n•  помешать запуску Windows;\n•  сломать программы и драйверы;\n•  привести к потере данных или переустановке системы.\n\nЭлементы из корзины иногда можно восстановить, но удалённые навсегда — нет. Отключайте защиту, только если точно знаете, что делаете.",
              "「{0}」は Windows またはインストール済みプログラムの一部です。\n\nここにあるファイルやフォルダーを削除すると、次のような問題が起きる可能性があります:\n•  Windows が起動しなくなる\n•  プログラムやドライバーが動作しなくなる\n•  データが失われる、またはシステムの再インストールが必要になる\n\nごみ箱に送った項目は復元できる場合がありますが、完全に削除した項目は復元できません。内容を十分に理解している場合にのみ保護を解除してください。",
              "“{0}”是 Windows 或已安装程序的一部分。\n\n删除此处的文件或文件夹可能会：\n•  导致 Windows 无法启动；\n•  损坏程序和驱动；\n•  造成数据丢失或需要重装系统。\n\n移到回收站的项目有时可以恢复，但永久删除的项目无法恢复。只有在完全清楚自己在做什么时才关闭保护。");
            A("I understand the risks and want to turn off protection", "Entendo os riscos e quero desativar a proteção", "Entiendo los riesgos y quiero desactivar la protección", "Я понимаю риски и хочу отключить защиту", "リスクを理解したうえで保護を解除します", "我了解风险并要关闭保护");
            A("Turn off protection", "Desativar proteção", "Desactivar protección", "Отключить защиту", "保護を解除", "关闭保护");
            A("Keep protected", "Manter protegido", "Mantener protegido", "Оставить защиту", "保護したままにする", "保持保护");
        }
    }
}
