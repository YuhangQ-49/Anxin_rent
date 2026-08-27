namespace AnXinRent.App.Services;
public interface IFileDialogService{string?ChooseSaveBackup();string?ChooseOpenBackup();string?ChooseSaveExcel();IReadOnlyList<string>ChooseAttachments();string?ChooseFolder(string title);}
