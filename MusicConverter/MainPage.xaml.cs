using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Foundation;
using Windows.Foundation.Collections;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Controls.Primitives;
using Windows.UI.Xaml.Data;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Navigation;
using Windows.Storage;
using System.Threading.Tasks;
using Windows.UI.Popups;

// 空白ページの項目テンプレートについては、https://go.microsoft.com/fwlink/?LinkId=402352&clcid=0x411 を参照してください

namespace MusicConverter
{
    /// <summary>
    /// それ自体で使用できる空白ページまたはフレーム内に移動できる空白ページ。
    /// </summary>
    public sealed partial class MainPage : Page
    {
        public MainPage()
        {
            this.InitializeComponent();
        }

        private async void btnSelectSrcDir_Click(object sender, RoutedEventArgs e)
        {
            var folderPicker = new Windows.Storage.Pickers.FolderPicker();
            folderPicker.SuggestedStartLocation = Windows.Storage.Pickers.PickerLocationId.Desktop;
            folderPicker.FileTypeFilter.Add("*");

            var folder = await folderPicker.PickSingleFolderAsync();
            if (folder != null)
            {
                // Application now has read/write access to all contents in the picked folder
                // (including other sub-folder contents)
                Windows.Storage.AccessCache.StorageApplicationPermissions.FutureAccessList.AddOrReplace("SrcDir", folder);
                txtSrcDir.Text = folder.Path;
            }

        }

        private async void btnSelectDestDir_Click(object sender, RoutedEventArgs e)
        {
            var folderPicker = new Windows.Storage.Pickers.FolderPicker();
            folderPicker.SuggestedStartLocation = Windows.Storage.Pickers.PickerLocationId.Desktop;
            folderPicker.FileTypeFilter.Add("*");

            var folder = await folderPicker.PickSingleFolderAsync();
            if (folder != null)
            {
                // Application now has read/write access to all contents in the picked folder
                // (including other sub-folder contents)
                Windows.Storage.AccessCache.StorageApplicationPermissions.FutureAccessList.AddOrReplace("DestDir", folder);
                txtDestDir.Text = folder.Path;
            }

        }

        private async void btnConvert_Click(object sender, RoutedEventArgs e)
        {
            btnSelectSrcDir.IsEnabled = false;
            btnSelectDestDir.IsEnabled = false;
            chkDeleteSrc.IsEnabled = false;
            btnConvert.IsEnabled = false;

            var srcDir = await Windows.Storage.AccessCache.StorageApplicationPermissions.FutureAccessList.GetFolderAsync("SrcDir");
            var destDir = await Windows.Storage.AccessCache.StorageApplicationPermissions.FutureAccessList.GetFolderAsync("DestDir");
            var deleteSrcFile = chkDeleteSrc.IsChecked ?? false;

            prgFileCount.Maximum = await getFileCount(srcDir, ".m4a");
            prgFileCount.Value = 0;

            txtPrgFileCount.Text = $"{prgFileCount.Value} / {prgFileCount.Maximum}";

            await convertProc(srcDir, destDir, deleteSrcFile);


            btnSelectSrcDir.IsEnabled = true;
            btnSelectDestDir.IsEnabled = true;
            chkDeleteSrc.IsEnabled = true;
            btnConvert.IsEnabled = true;

            await new MessageDialog("完了").ShowAsync();

        }

        private async Task convertProc(StorageFolder srcDir, StorageFolder destDir, bool deleteSrcFile)
        {
            foreach (var item in await srcDir.GetItemsAsync())
            {
                if (item is StorageFile)
                {
                    var srcFile = (StorageFile)item;

                    if (srcFile.FileType.ToLower() == ".m4a")
                    {
                        try {
                            var destFile = await destDir.CreateFileAsync($"{srcFile.DisplayName}.mp3", CreationCollisionOption.ReplaceExisting);
                            var result = await ConvertToMp3Manager.ConvertAudioAsync(srcFile, destFile, AudioFormat.MP3);
                        }
                        catch
                        {

                        }
                        finally
                        {
                            if (deleteSrcFile)
                            {
                                await srcFile.DeleteAsync();
                            }

                            prgFileCount.Value += 1;
                            txtPrgFileCount.Text = $"{prgFileCount.Value} / {prgFileCount.Maximum}";
                        }
                    }
                }
                else if (item is StorageFolder)
                {
                    var srcSubDir = (StorageFolder)item;
                    var destSubDir = await destDir.CreateFolderAsync(srcSubDir.Name, CreationCollisionOption.OpenIfExists);
                    await convertProc(srcSubDir, destSubDir, deleteSrcFile);
                }
            }


        }

        private async Task<int> getFileCount(StorageFolder dir, string ext)
        {
            var fileCount = 0;

            foreach (var item in await dir.GetItemsAsync())
            {
                if (item is StorageFile)
                {
                    var file = (StorageFile)item;

                    if (file.FileType.ToLower() == ext)
                    {
                        fileCount++;
                    }
                }
                else if (item is StorageFolder)
                {
                    var subDir = (StorageFolder)item;
                    var subFileCount = await getFileCount(subDir, ext);
                    fileCount += subFileCount;
                }
            }

            return fileCount;
        }
    }
}
