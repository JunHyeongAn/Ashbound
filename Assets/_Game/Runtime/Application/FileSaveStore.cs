using System;
using System.IO;
using System.Text;

namespace Ashbound.Application
{
    /// <summary>파일 이름은 슬롯별로 고정하며 변환기는 플랫폼에서 주입한다.</summary>
    public interface ISaveStore
    {
        void Write(SaveData data);
        SaveData Read(out bool backup);
    }

    /// <summary>원본 검증, 같은 디렉터리의 임시 쓰기, 재검증, 원자 교체 순서로 저장한다.</summary>
    public sealed class FileSaveStore : ISaveStore
    {
        private readonly string _path;
        private readonly Func<SaveData,string> _encode;
        private readonly Func<string,SaveData> _decode;

        public FileSaveStore(string path, Func<SaveData,string> encode, Func<string,SaveData> decode)
        {
            _path = Path.GetFullPath(path);
            _encode = encode;
            _decode = decode;
        }

        private SaveData Verified(string path)
        {
            if (new FileInfo(path).Length > 65536) throw new InvalidDataException("슬롯 크기를 확인하세요.");
            try
            {
                var data = _decode(File.ReadAllText(path, Encoding.UTF8));
                if (data == null) throw new InvalidDataException("빈 저장 파일입니다.");
                data.Restore();
                return data;
            }
            catch (ArgumentException error)
            {
                throw new InvalidDataException("저장 형식 오류", error);
            }
        }

        /// <summary>손상된 원본은 보존한다. 상위 버전은 자동 복구로 대체하지 않는다.</summary>
        public SaveData Read(out bool backup)
        {
            backup = false;
            try { return Verified(_path); }
            catch (Exception error) when ((error is InvalidDataException || error is FileNotFoundException)
                && File.Exists(_path + ".bak"))
            {
                backup = true;
                return Verified(_path + ".bak");
            }
        }

        public void Write(SaveData data)
        {
            data.Restore();
            Directory.CreateDirectory(Path.GetDirectoryName(_path));
            bool exists = File.Exists(_path);
            bool damaged = false;
            if (exists)
            {
                try { Verified(_path); }
                catch (InvalidDataException) { damaged = true; }
            }
            string temp = _path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temp, _encode(data), new UTF8Encoding(false));
                Verified(temp);
                if (!exists) File.Move(temp, _path);
                else
                {
                    // 손상 원본은 별도 보존해 마지막 정상 백업을 덮어쓰지 않는다.
                    string previous = damaged ? _path + "." + Guid.NewGuid().ToString("N") + ".invalid" : _path + ".bak";
                    File.Replace(temp, _path, previous);
                }
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
        }
    }
}
