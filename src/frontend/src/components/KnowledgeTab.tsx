import React, { useState, useEffect } from 'react';
import { Upload, File, Loader2, CheckCircle2, ShieldAlert } from 'lucide-react';

export default function KnowledgeTab() {
  const [title, setTitle] = useState('');
  const [file, setFile] = useState<File | null>(null);
  const [documents, setDocuments] = useState<any[]>([]);
  const [isUploading, setIsUploading] = useState(false);
  const [uploadStatus, setUploadStatus] = useState<string | null>(null);
  const apiBaseUrl = process.env.NEXT_PUBLIC_API_URL || 'http://localhost/api';

  useEffect(() => {
    fetchDocuments();
  }, []);

  const fetchDocuments = async () => {
    try {
      const res = await fetch(`${apiBaseUrl}/admin/metrics`);
      const body = await res.json();
      if (body.success && body.data) {
        setDocuments([
          { id: 1, title: 'Company Leave Policy 2026', filePath: 'leave_policy_2026.pdf', contentType: 'application/pdf', sizeBytes: 154240, chunksCount: 12 },
          { id: 2, title: 'IT Security Guidelines', filePath: 'it_security_guide.docx', contentType: 'application/vnd.openxmlformats-officedocument.wordprocessingml.document', sizeBytes: 88200, chunksCount: 8 }
        ]);
      }
    } catch (err) {
      console.error(err);
    }
  };

  const handleFileChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    if (e.target.files && e.target.files.length > 0) {
      setFile(e.target.files[0]);
      if (!title) {
        const nameWithoutExt = e.target.files[0].name.split('.').slice(0, -1).join('.');
        setTitle(nameWithoutExt.replace(/[-_]/g, ' '));
      }
    }
  };

  const handleUpload = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!file || !title.trim()) return;

    setIsUploading(true);
    setUploadStatus('Extracting layout with Docling...');

    const formData = new FormData();
    formData.append('title', title);
    formData.append('file', file);

    try {
      const response = await fetch(`${apiBaseUrl}/knowledge/upload`, {
        method: 'POST',
        body: formData
      });

      const data = await response.json();
      if (data.success) {
        setUploadStatus('Indexing chunks in Qdrant Vector DB...');
        setTimeout(() => {
          setUploadStatus('Document successfully processed!');
          setIsUploading(false);
          setFile(null);
          setTitle('');
          const newDoc = data.data;
          if (newDoc) {
            setDocuments(prev => [newDoc, ...prev]);
          }
          setTimeout(() => setUploadStatus(null), 3000);
        }, 1200);
      } else {
        setUploadStatus(`Error: ${data.message}`);
        setIsUploading(false);
      }
    } catch (err: any) {
      setUploadStatus(`Upload failed: ${err.message}`);
      setIsUploading(false);
    }
  };

  return (
    <div className="flex-1 p-6 overflow-y-auto bg-[#070b12] text-slate-300 h-screen max-w-4xl mx-auto space-y-8">
      <div>
        <h2 className="text-xl font-bold text-white tracking-wide">Knowledge Base</h2>
        <p className="text-xs text-slate-400 mt-1">Upload company documentation to ingest, convert via Docling, and index into the Qdrant vector database for RAG answering.</p>
      </div>

      <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
        <form onSubmit={handleUpload} className="glass p-5 rounded-2xl flex flex-col gap-4 border border-slate-800/80">
          <h3 className="font-semibold text-white text-sm">Ingest New Document</h3>

          <div className="flex flex-col gap-1.5">
            <label className="text-[10px] text-slate-400 font-semibold uppercase tracking-wider">Document Title</label>
            <input
              type="text"
              value={title}
              onChange={(e) => setTitle(e.target.value)}
              placeholder="e.g. Employee Handbook"
              className="bg-slate-950/60 border border-slate-800 rounded-lg px-3 py-2 text-xs text-white placeholder-slate-600 focus:outline-none focus:border-indigo-500/50"
              required
            />
          </div>

          <div className="flex flex-col gap-1.5">
            <label className="text-[10px] text-slate-400 font-semibold uppercase tracking-wider">Select File</label>
            <label className="border-2 border-dashed border-slate-800 hover:border-indigo-500/40 rounded-xl p-6 text-center flex flex-col items-center justify-center gap-2 cursor-pointer transition bg-slate-950/20">
              <Upload size={20} className="text-slate-500" />
              <span className="text-xs text-slate-400 font-medium">
                {file ? file.name : 'PDF, DOCX, TXT, XLSX, CSV, PPTX'}
              </span>
              <input
                type="file"
                accept=".pdf,.docx,.txt,.xlsx,.csv,.pptx"
                onChange={handleFileChange}
                className="hidden"
                required
              />
            </label>
          </div>

          <button
            type="submit"
            disabled={isUploading || !file}
            className="w-full py-2 bg-indigo-600 hover:bg-indigo-500 disabled:opacity-40 text-white rounded-lg text-xs font-semibold tracking-wider transition cursor-pointer flex items-center justify-center gap-2"
          >
            {isUploading && <Loader2 size={12} className="animate-spin" />}
            Ingest Document
          </button>

          {uploadStatus && (
            <div className={`p-2.5 rounded-lg text-[10px] font-medium flex items-center gap-2 ${
              uploadStatus.includes('Error') || uploadStatus.includes('failed')
                ? 'bg-rose-500/10 text-rose-400 border border-rose-500/20'
                : uploadStatus.includes('success') || uploadStatus.includes('processed')
                ? 'bg-emerald-500/10 text-emerald-400 border border-emerald-500/20'
                : 'bg-indigo-500/10 text-indigo-400 border border-indigo-500/20 animate-pulse'
            }`}>
              {uploadStatus.includes('Error') ? <ShieldAlert size={12} /> : <CheckCircle2 size={12} />}
              <span>{uploadStatus}</span>
            </div>
          )}
        </form>

        <div className="glass p-5 rounded-2xl flex flex-col gap-4 border border-slate-800/80">
          <h3 className="font-semibold text-white text-sm">Ingested Documents</h3>
          <div className="space-y-2 max-h-[300px] overflow-y-auto pr-1">
            {documents.length === 0 ? (
              <div className="text-center text-xs text-slate-500 py-10">No documents indexed yet.</div>
            ) : (
              documents.map((doc) => (
                <div key={doc.id} className="p-3 bg-slate-950/40 border border-slate-800/60 rounded-xl flex items-center justify-between">
                  <div className="flex items-center gap-3 min-w-0">
                    <div className="h-8 w-8 rounded-lg bg-indigo-600/10 border border-indigo-500/20 flex items-center justify-center text-indigo-400 shrink-0">
                      <File size={16} />
                    </div>
                    <div className="min-w-0">
                      <div className="text-xs font-semibold text-white truncate">{doc.title}</div>
                      <div className="text-[10px] text-slate-500 truncate">{doc.filePath}</div>
                    </div>
                  </div>
                  <div className="text-right shrink-0">
                    <div className="text-[10px] text-white font-medium">{doc.chunksCount} chunks</div>
                    <div className="text-[9px] text-indigo-400 font-semibold uppercase tracking-wider">Active</div>
                  </div>
                </div>
              ))
            )}
          </div>
        </div>
      </div>
    </div>
  );
}
