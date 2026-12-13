using SelfStudy.Core.Hanja;
using SelfStudy.Core.Records;
using SelfStudy.Core.Vocab;

namespace SelfStudy.Windows.Shell;

/// <summary>
/// exe 옆 폴더 구성
///   setting\   공유 설정 (빌드 때 솔루션 루트의 setting 복사). kice_dict.json = 단어장 (KICE 기초 어휘), hanja.json = 한자 사전
///   records\   학습 기록 (study.json, 실행 중 생성)
///   logs\      오류 기록
///   bgm\       배경 음악 (빌드 때 assets/bgm 복사)
/// </summary>
public static class AppPaths
{
    public static string BaseDir => AppContext.BaseDirectory;
    public static string SettingDir => Path.Combine(BaseDir, "setting");
    public static string RecordDir => Path.Combine(BaseDir, "records");
    public static string LogDir => Path.Combine(BaseDir, "logs");
    public static string BgmDir => Path.Combine(BaseDir, "bgm");

    public static string WordsPath => Path.Combine(SettingDir, WordBook.FileName);
    public static string HanjaPath => Path.Combine(SettingDir, HanjaDictionary.FileName);
    public static string RecordPath => Path.Combine(RecordDir, RecordStore.FileName);
}
