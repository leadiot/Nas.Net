cd net11.0

del *.pdb

del *.json

del iam*

copy Scm.Common.dll ..\netstandard2.0\Scm.Common.dll

copy Scm.Common.Dto.dll ..\netstandard2.0\Scm.Common.Dto.dll

del scm.common.*

del scm.express.dll

del scm.api.dll

del scm.api.exe

cd ..

cd netstandard2.0

del *.pdb